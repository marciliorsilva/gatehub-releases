using System.Text;
using System.Xml;

namespace comandasXml.Services
{
    /// <summary>
    /// Serviço para gerar XMLs das comandas
    /// </summary>
    public class XmlGeneratorService
    {
        /// <summary>
        /// Gera o XML de uma comanda não formato especificado
        /// </summary>
        /// <param name="numeroComanda">Número da comanda (será formatado com 3 dígitos)</param>
        /// <param name="evento">Evento: "L" (Liberado) ou "C" (Bloqueado/Cadastrado)</param>
        /// <returns>String contendo o XML gerado</returns>
        public string GenerateComandaXml(int numeroComanda, string evento)
        {
            // Validar evento
            if (evento != "L" && evento != "C")
            {
                throw new ArgumentException("Evento deve ser 'L' (Liberado) ou 'C' (Bloqueado)", nameof(evento));
            }

            // Formatar número da comanda com 3 dígitos
            string idComanda = numeroComanda.ToString("D3");

            var settings = new XmlWriterSettings
            {
                Indent = true,
                IndentChars = "  ",
                Encoding = Encoding.UTF8,
                OmitXmlDeclaration = false
            };

            using var stringWriter = new StringWriter();
            using var writer = XmlWriter.Create(stringWriter, settings);

            // <DATAPACKET Version="2.0">
            writer.WriteStartElement("DATAPACKET");
            writer.WriteAttributeString("Version", "2.0");

            // <METADATA>
            writer.WriteStartElement("METADATA");

            // <FIELDS>
            writer.WriteStartElement("FIELDS");

            // <FIELD attrname="ID_COMANDA" fieldtype="string" WIDTH="20"/>
            writer.WriteStartElement("FIELD");
            writer.WriteAttributeString("attrname", "ID_COMANDA");
            writer.WriteAttributeString("fieldtype", "string");
            writer.WriteAttributeString("WIDTH", "20");
            writer.WriteEndElement(); // FIELD

            // <FIELD attrname="EVENTO" fieldtype="string" WIDTH="1"/>
            writer.WriteStartElement("FIELD");
            writer.WriteAttributeString("attrname", "EVENTO");
            writer.WriteAttributeString("fieldtype", "string");
            writer.WriteAttributeString("WIDTH", "1");
            writer.WriteEndElement(); // FIELD

            writer.WriteEndElement(); // FIELDS

            // <PARAMS/>
            writer.WriteStartElement("PARAMS");
            writer.WriteEndElement(); // PARAMS

            writer.WriteEndElement(); // METADATA

            // <ROWDATA>
            writer.WriteStartElement("ROWDATA");

            // <ROW RowState="12" ID_COMANDA="001" EVENTO="C" ORIGEM="INTERNA"/>
            writer.WriteStartElement("ROW");
            writer.WriteAttributeString("RowState", "12");
            writer.WriteAttributeString("ID_COMANDA", idComanda);
            writer.WriteAttributeString("EVENTO", evento);
            writer.WriteAttributeString("ORIGEM", "INTERNA");
            writer.WriteEndElement(); // ROW

            writer.WriteEndElement(); // ROWDATA

            writer.WriteEndElement(); // DATAPACKET

            writer.Flush();
            return stringWriter.ToString();
        }

        /// <summary>
        /// Salva o XML da comanda na pasta especificada.
        ///
        /// Estratégia: aguarda <paramref name="delayMs"/> ms (fire-and-forget) e grava
        /// diretamente no nome final — sem arquivo .tmp intermediário.
        /// O delay garante que o banco já está atualizado antes de o sistema externo ler o XML.
        /// Durante a escrita o arquivo fica bloqueado; o XmlMonitorService tem retry para isso.
        /// </summary>
        public Task<(bool success, string message, string? filePath)> SaveComandaXmlAsync(
            int numeroComanda, string evento, string pastaDestino, int delayMs = 1_500)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(pastaDestino))
                    return Task.FromResult((false, "Pasta de destino não informada", (string?)null));

                if (!Directory.Exists(pastaDestino))
                    return Task.FromResult((false, $"Pasta de destino não existe: {pastaDestino}", (string?)null));

                string xmlContent = GenerateComandaXml(numeroComanda, evento);

                string idComanda  = numeroComanda.ToString("D3");
                string statusNome = evento == "L" ? "LIBERADO" : "BLOQUEADO";
                string fileName   = $"COMANDA {idComanda} {statusNome}.xml";
                string finalPath  = Path.Combine(pastaDestino, fileName);

                // Aguarda e grava diretamente no nome final em background — não bloqueia a resposta IPC.
                // Retry com backoff para tolerar lock temporário por sistema externo ou antivírus em UNC.
                _ = Task.Run(async () =>
                {
                    if (delayMs > 0)
                        await Task.Delay(delayMs);

                    // 4 tentativas: imediata + 300ms + 800ms + 1500ms entre elas
                    int[] retryGaps = { 300, 800, 1500 };
                    const int totalAttempts = 4;
                    Exception? lastEx = null;

                    for (int attempt = 1; attempt <= totalAttempts; attempt++)
                    {
                        try
                        {
                            await File.WriteAllTextAsync(finalPath, xmlContent, Encoding.UTF8);
                            var attemptSuffix = attempt > 1 ? $" (tentativa {attempt})" : string.Empty;
                            Console.WriteLine($"[XmlGeneratorService] XML publicado: {fileName}{attemptSuffix}");
                            LoggerService.Operational("XML", $"XML publicado: {fileName}{attemptSuffix}");
                            return; // sucesso
                        }
                        catch (IOException ioEx)
                        {
                            lastEx = ioEx;
                            if (attempt < totalAttempts)
                            {
                                Console.WriteLine($"[XmlGeneratorService] Arquivo em uso, aguardando {retryGaps[attempt - 1]}ms " +
                                                  $"(tentativa {attempt}/{totalAttempts}): {ioEx.Message}");
                                await Task.Delay(retryGaps[attempt - 1]);
                            }
                        }
                        catch (Exception ex)
                        {
                            // Erro não recuperável (permissão, path inválido etc) — não adianta retomar
                            Console.WriteLine($"[XmlGeneratorService] Erro não recuperável ao gravar {fileName}: {ex.Message}");
                            LoggerService.Error(ex, $"[XmlGeneratorService] Erro ao gravar {finalPath}");
                            return;
                        }
                    }

                    // Esgotou todas as tentativas — registra como erro definitivo
                    Console.WriteLine($"[XmlGeneratorService] Falha definitiva ao gravar {fileName} após {totalAttempts} tentativas");
                    LoggerService.Error(lastEx!, $"[XmlGeneratorService] Falha definitiva ao gravar {finalPath} após {totalAttempts} tentativas (arquivo em uso persistente)");
                });

                return Task.FromResult((true, $"XML agendado para publicação em {delayMs}ms: {fileName}", (string?)finalPath));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[XmlGeneratorService] Erro ao salvar XML: {ex.Message}");
                LoggerService.Error(ex, $"[XmlGeneratorService] Erro ao salvar XML da comanda {numeroComanda}");
                return Task.FromResult((false, $"Erro ao salvar XML: {ex.Message}", (string?)null));
            }
        }

        /// <summary>
        /// Grava o XML de uma comanda diretamente (sem fire-and-forget, sem delay inicial).
        /// Aguarda a conclusão real da escrita e retorna o resultado.
        /// Utiliza retry com backoff para tolerar locks temporários em paths UNC.
        /// </summary>
        public async Task<(bool success, string message, string? filePath)> WriteXmlDirectAsync(
            int numeroComanda, string evento, string pastaDestino)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(pastaDestino))
                    return (false, "Pasta de destino não informada", null);

                if (!Directory.Exists(pastaDestino))
                    return (false, $"Pasta de destino não existe: {pastaDestino}", null);

                string xmlContent = GenerateComandaXml(numeroComanda, evento);
                string fileName = GetXmlFileName(numeroComanda, evento);
                string finalPath = Path.Combine(pastaDestino, fileName);

                int[] retryGaps = { 300, 800, 1500 };
                const int totalAttempts = 4;
                Exception? lastEx = null;

                for (int attempt = 1; attempt <= totalAttempts; attempt++)
                {
                    try
                    {
                        await File.WriteAllTextAsync(finalPath, xmlContent, Encoding.UTF8);
                        var msg = $"XML salvo: {fileName}" + (attempt > 1 ? $" (tentativa {attempt})" : string.Empty);
                        Console.WriteLine($"[XmlGeneratorService] {msg}");
                        LoggerService.Operational("XML", msg);
                        return (true, msg, finalPath);
                    }
                    catch (IOException ioEx)
                    {
                        lastEx = ioEx;
                        if (attempt < totalAttempts)
                        {
                            Console.WriteLine($"[XmlGeneratorService] Arquivo em uso, aguardando {retryGaps[attempt - 1]}ms " +
                                              $"(tentativa {attempt}/{totalAttempts}): {ioEx.Message}");
                            await Task.Delay(retryGaps[attempt - 1]);
                        }
                    }
                    catch (Exception ex)
                    {
                        LoggerService.Error(ex, $"[XmlGeneratorService] Erro não recuperável ao gravar {finalPath}");
                        return (false, $"Erro ao gravar XML: {ex.Message}", null);
                    }
                }

                var failMsg = $"Falha ao gravar XML após {totalAttempts} tentativas: {lastEx!.Message}";
                Console.WriteLine($"[XmlGeneratorService] {failMsg}");
                LoggerService.Error(lastEx!, $"[XmlGeneratorService] Falha definitiva ao gravar {finalPath} após {totalAttempts} tentativas (arquivo em uso persistente)");
                return (false, failMsg, null);
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, $"[XmlGeneratorService] Erro ao gravar XML da comanda {numeroComanda}");
                return (false, $"Erro ao gravar XML: {ex.Message}", null);
            }
        }

        /// <summary>
        /// Obtém o nome do arquivo XML para uma comanda
        /// </summary>
        public string GetXmlFileName(int numeroComanda, string evento)
        {
            string idComanda = numeroComanda.ToString("D3");
            string statusNome = evento == "L" ? "LIBERADO" : "BLOQUEADO";
            return $"COMANDA {idComanda} {statusNome}.xml";
        }
    }
}

