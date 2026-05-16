using System.Text;
using comandasXml.Services.AccessControl.Lab;
using MHControladoras.Unit.Tests.Helpers;

namespace MHControladoras.Unit.Tests.XmlParser;

/// <summary>
/// Testes unitários para XmlEventParser.ParseFile.
/// Cobrem encoding (UTF-8, UTF-16 LE/BE, BOM), formatos válidos/inválidos,
/// propagação de IOException e todos os caminhos de falha.
/// Não requerem banco, rede ou qualquer mock — apenas arquivos temporários locais.
/// </summary>
public class XmlEventParserTests : IClassFixture<TempFolderFixture>
{
    private readonly TempFolderFixture _tmp;

    public XmlEventParserTests(TempFolderFixture tmp) => _tmp = tmp;

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static string BuildXml(string comandaId, string evento, string? origem = null)
    {
        var origemAttr = origem != null ? $" ORIGEM=\"{origem}\"" : "";
        return $"<DATAPACKET Version=\"2.0\"><ROWDATA>" +
               $"<ROW RowState=\"12\" ID_COMANDA=\"{comandaId}\" EVENTO=\"{evento}\"{origemAttr} />" +
               $"</ROWDATA></DATAPACKET>";
    }

    // ── Cenários válidos ──────────────────────────────────────────────────────

    [Fact]
    public void ParseFile_EventoC_RetornaSuccessComEventoBloqueada()
    {
        var path = _tmp.WriteText(BuildXml("031", "C"));

        var result = XmlEventParser.ParseFile(path);

        Assert.True(result.Success);
        Assert.False(result.IsInternal);
        Assert.Equal("031", result.ComandaId);
        Assert.Equal("C", result.Evento);
        Assert.Equal("bloqueada", result.EventoText);
        Assert.Null(result.Error);
        Assert.Equal(path, result.FilePath);
    }

    [Fact]
    public void ParseFile_EventoL_RetornaSuccessComEventoLiberada()
    {
        var path = _tmp.WriteText(BuildXml("007", "L"));

        var result = XmlEventParser.ParseFile(path);

        Assert.True(result.Success);
        Assert.Equal("L", result.Evento);
        Assert.Equal("liberada", result.EventoText);
    }

    [Fact]
    public void ParseFile_OrigemInternaUppercase_RetornaIsInternalTrue()
    {
        var path = _tmp.WriteText(BuildXml("015", "L", origem: "INTERNA"));

        var result = XmlEventParser.ParseFile(path);

        Assert.True(result.Success);
        Assert.True(result.IsInternal);
        Assert.Equal("ignorado", result.EventoText);
        Assert.Equal("015", result.ComandaId);
    }

    [Fact]
    public void ParseFile_OrigemInternaLowercase_IsInternalTrueOrdinalIgnoreCase()
    {
        var path = _tmp.WriteText(BuildXml("015", "L", origem: "interna"));

        var result = XmlEventParser.ParseFile(path);

        Assert.True(result.IsInternal);
    }

    [Fact]
    public void ParseFile_EventoDesconhecido_EventoTextDesconhecido()
    {
        var path = _tmp.WriteText(BuildXml("020", "X"));

        var result = XmlEventParser.ParseFile(path);

        Assert.True(result.Success);
        Assert.False(result.IsInternal);
        Assert.Equal("desconhecido", result.EventoText);
    }

    [Fact]
    public void ParseFile_ComDeclaracaoXml_ParseCorretoAposStrip()
    {
        var xml = "<?xml version=\"1.0\" encoding=\"utf-8\"?>" + BuildXml("042", "C");
        var path = _tmp.WriteText(xml);

        var result = XmlEventParser.ParseFile(path);

        Assert.True(result.Success);
        Assert.Equal("042", result.ComandaId);
        Assert.Equal("bloqueada", result.EventoText);
    }

    [Fact]
    public void ParseFile_ComandaIdComZerosAEsquerda_ValorPreservado()
    {
        var path = _tmp.WriteText(BuildXml("007", "C"));

        var result = XmlEventParser.ParseFile(path);

        Assert.True(result.Success);
        Assert.Equal("007", result.ComandaId);
    }

    // ── Encoding com BOM ─────────────────────────────────────────────────────

    [Fact]
    public void ParseFile_Utf16LeBom_ParseCorreto()
    {
        // Simula arquivo Delphi com BOM FF FE
        var xmlContent = BuildXml("010", "L");
        var utf16Bytes = Encoding.Unicode.GetBytes(xmlContent);   // UTF-16 LE
        var bom = new byte[] { 0xFF, 0xFE };
        var path = _tmp.WriteBytes(bom.Concat(utf16Bytes).ToArray());

        var result = XmlEventParser.ParseFile(path);

        Assert.True(result.Success);
        Assert.Equal("010", result.ComandaId);
        Assert.Equal("liberada", result.EventoText);
    }

    [Fact]
    public void ParseFile_Utf16BeBom_ParseCorreto()
    {
        var xmlContent = BuildXml("011", "C");
        var utf16Bytes = Encoding.BigEndianUnicode.GetBytes(xmlContent);  // UTF-16 BE
        var bom = new byte[] { 0xFE, 0xFF };
        var path = _tmp.WriteBytes(bom.Concat(utf16Bytes).ToArray());

        var result = XmlEventParser.ParseFile(path);

        Assert.True(result.Success);
        Assert.Equal("011", result.ComandaId);
    }

    [Fact]
    public void ParseFile_Utf8Bom_ParseCorreto()
    {
        var xmlContent = BuildXml("005", "C");
        var utf8Bytes = Encoding.UTF8.GetBytes(xmlContent);
        var bom = new byte[] { 0xEF, 0xBB, 0xBF };
        var path = _tmp.WriteBytes(bom.Concat(utf8Bytes).ToArray());

        var result = XmlEventParser.ParseFile(path);

        Assert.True(result.Success);
        Assert.Equal("005", result.ComandaId);
    }

    // ── Cenários de falha ─────────────────────────────────────────────────────

    [Fact]
    public void ParseFile_ArquivoInexistente_RetornaFailure()
    {
        var path = Path.Combine(_tmp.FolderPath, "nao_existe.xml");

        var result = XmlEventParser.ParseFile(path);

        Assert.False(result.Success);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void ParseFile_ArquivoVazio_RetornaFailure()
    {
        var path = _tmp.WriteBytes(Array.Empty<byte>());

        var result = XmlEventParser.ParseFile(path);

        Assert.False(result.Success);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void ParseFile_XmlMalformado_RetornaFailure()
    {
        var path = _tmp.WriteText("this is not xml at all");

        var result = XmlEventParser.ParseFile(path);

        Assert.False(result.Success);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void ParseFile_SemElementoROW_RetornaFailureComMensagem()
    {
        var path = _tmp.WriteText("<DATAPACKET Version=\"2.0\"><ROWDATA></ROWDATA></DATAPACKET>");

        var result = XmlEventParser.ParseFile(path);

        Assert.False(result.Success);
        Assert.Contains("ROW", result.Error);
    }

    [Fact]
    public void ParseFile_SemAtributoIdComanda_RetornaFailureComMensagem()
    {
        var path = _tmp.WriteText("<DATAPACKET><ROWDATA><ROW EVENTO=\"C\" /></ROWDATA></DATAPACKET>");

        var result = XmlEventParser.ParseFile(path);

        Assert.False(result.Success);
        Assert.Contains("ID_COMANDA", result.Error);
    }

    [Fact]
    public void ParseFile_SemAtributoEvento_RetornaFailureComMensagem()
    {
        var path = _tmp.WriteText("<DATAPACKET><ROWDATA><ROW ID_COMANDA=\"031\" /></ROWDATA></DATAPACKET>");

        var result = XmlEventParser.ParseFile(path);

        Assert.False(result.Success);
        Assert.Contains("EVENTO", result.Error);
    }

    // ── IOException propaga para retry ───────────────────────────────────────

    [Fact]
    public void ParseFile_ArquivoEmUso_LancaIoExceptionParaRetry()
    {
        // IOException deve propagar sem ser capturada — é responsabilidade do caller
        var path = _tmp.WriteText(BuildXml("001", "C"));

        using var fs = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        Assert.Throws<IOException>(() => XmlEventParser.ParseFile(path));
    }
}
