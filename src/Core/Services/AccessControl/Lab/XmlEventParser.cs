using System.Text;
using System.Xml.Linq;

namespace comandasXml.Services.AccessControl.Lab
{
    /// <summary>
    /// Parser estático para arquivos XML no formato DATAPACKET gerados pelo sistema de caixa.
    ///
    /// Formato esperado:
    /// <code>
    /// &lt;?xml version="1.0" encoding="utf-16"?&gt;
    /// &lt;DATAPACKET Version="2.0"&gt;
    ///   &lt;METADATA&gt;...&lt;/METADATA&gt;
    ///   &lt;ROWDATA&gt;
    ///     &lt;ROW RowState="12" ID_COMANDA="002" EVENTO="C" /&gt;
    ///   &lt;/ROWDATA&gt;
    /// &lt;/DATAPACKET&gt;
    /// </code>
    ///
    /// EVENTO = "C" → bloqueada | EVENTO = "L" → liberada | outros → desconhecido
    ///
    /// Encoding: lê bytes brutos e detecta encoding pelo BOM. Sem BOM, assume UTF-8
    /// (sistemas Delphi frequentemente declaram utf-16 na header mas gravam em UTF-8/ANSI).
    /// A declaração XML é removida antes do parse para evitar conflito de encoding.
    ///
    /// IOException (arquivo em uso) NÃO é capturado — propaga para a lógica de retry
    /// em XmlMonitorService.ProcessFileAsync.
    /// </summary>
    public static class XmlEventParser
    {
        /// <summary>
        /// Lê e interpreta um arquivo XML DATAPACKET.
        /// Retorna o resultado do parse — Success=false se o arquivo não contiver
        /// dados válidos ou se ocorrer erro de leitura não-IO.
        ///
        /// <para><b>Importante:</b> IOException (arquivo em uso por outro processo) não é
        /// tratada aqui — é relançada para que o caller possa implementar retry.</para>
        /// </summary>
        /// <exception cref="IOException">Arquivo em uso por outro processo.</exception>
        public static XmlParseResult ParseFile(string filePath)
        {
            try
            {
                var bytes      = File.ReadAllBytes(filePath);
                var xmlContent = DecodeXmlContent(bytes);
                xmlContent     = StripXmlDeclaration(xmlContent);

                var doc = XDocument.Parse(xmlContent);
                var row = doc.Descendants("ROW").FirstOrDefault();

                if (row == null)
                    return XmlParseResult.Failure(filePath, "Elemento ROW não encontrado no XML.");

                var comandaId = row.Attribute("ID_COMANDA")?.Value?.Trim();
                var evento    = row.Attribute("EVENTO")?.Value?.Trim();
                var origem    = row.Attribute("ORIGEM")?.Value?.Trim();

                if (string.IsNullOrWhiteSpace(comandaId))
                    return XmlParseResult.Failure(filePath, "Atributo ID_COMANDA ausente ou vazio.");

                if (string.IsNullOrWhiteSpace(evento))
                    return XmlParseResult.Failure(filePath, "Atributo EVENTO ausente ou vazio.");

                // XML gerado internamente — não deve ser reprocessado pelo monitor
                if (string.Equals(origem, "INTERNA", StringComparison.OrdinalIgnoreCase))
                    return XmlParseResult.Internal(filePath, comandaId, evento);

                var eventoText = evento.ToUpperInvariant() switch
                {
                    "C" => "bloqueada",
                    "L" => "liberada",
                    _   => "desconhecido",
                };

                return XmlParseResult.Ok(filePath, comandaId, evento, eventoText);
            }
            catch (FileNotFoundException ex)
            {
                return XmlParseResult.Failure(filePath, $"Arquivo não encontrado: {ex.Message}");
            }
            catch (IOException)
            {
                throw; // Propaga para retry em ProcessFileAsync
            }
            catch (Exception ex)
            {
                return XmlParseResult.Failure(filePath, $"Erro ao ler XML: {ex.Message}");
            }
        }

        /// <summary>
        /// Detecta encoding pelos bytes de BOM e decodifica para string.
        /// Sem BOM, assume UTF-8 (encoding real na maioria dos arquivos Delphi
        /// mesmo quando a declaração XML diz utf-16).
        /// </summary>
        private static string DecodeXmlContent(byte[] bytes)
        {
            // UTF-16 LE com BOM (FF FE) — formato padrão Delphi quando BOM presente
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);

            // UTF-16 BE com BOM (FE FF)
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
                return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);

            // UTF-8 com BOM (EF BB BF)
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);

            // Sem BOM: usa UTF-8 independentemente da declaração encoding no XML.
            // Sistemas Delphi frequentemente gravam em UTF-8/ANSI mas declaram utf-16.
            return Encoding.UTF8.GetString(bytes);
        }

        private static string StripXmlDeclaration(string xml)
        {
            var trimmed = xml.TrimStart();
            if (trimmed.StartsWith("<?xml", StringComparison.OrdinalIgnoreCase))
            {
                var end = trimmed.IndexOf("?>", StringComparison.Ordinal);
                if (end >= 0)
                    return trimmed[(end + 2)..].TrimStart();
            }
            return trimmed;
        }
    }

    /// <summary>Resultado do parse de um arquivo XML DATAPACKET.</summary>
    public class XmlParseResult
    {
        public bool   Success    { get; private init; }
        /// <summary>True quando o XML contém ORIGEM="INTERNA" — gerado pelo próprio sistema.</summary>
        public bool   IsInternal { get; private init; }
        public string FilePath   { get; private init; } = string.Empty;
        public string ComandaId  { get; private init; } = string.Empty;
        public string Evento     { get; private init; } = string.Empty;
        public string EventoText { get; private init; } = string.Empty;
        public string? Error     { get; private init; }

        public static XmlParseResult Ok(string path, string comandaId, string evento, string eventoText) =>
            new() { Success = true, FilePath = path, ComandaId = comandaId, Evento = evento, EventoText = eventoText };

        /// <summary>XML identificado como origem interna — deve ser excluído sem reprocessar a base.</summary>
        public static XmlParseResult Internal(string path, string comandaId, string evento) =>
            new() { Success = true, IsInternal = true, FilePath = path, ComandaId = comandaId, Evento = evento, EventoText = "ignorado" };

        public static XmlParseResult Failure(string path, string error) =>
            new() { Success = false, FilePath = path, Error = error };
    }
}
