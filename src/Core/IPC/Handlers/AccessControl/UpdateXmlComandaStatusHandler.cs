using System.Data.SqlClient;
using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services.Base;

namespace comandasXml.IPC.Handlers.AccessControl
{
    /// <summary>
    /// Registra em xml_eventos_log quando um evento de status XML é recebido.
    ///
    /// Ação: "ac-xml-update-status"
    /// Payload: { comandaNumero: number, status: "LIBERADA" | "BLOQUEADA", controladoraId?: string }
    /// Resposta: { updated: bool }
    /// </summary>
    public class UpdateXmlComandaStatusHandler : IIPCHandler
    {
        private readonly XmlEventLogService _logService = new();

        public string ActionName => "ac-xml-update-status";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                int    numero        = -1;
                string status        = string.Empty;
                string? controladoraId = null;

                if (message.Data is JsonElement el && el.ValueKind == JsonValueKind.Object)
                {
                    if (el.TryGetProperty("comandaNumero", out var np) && np.ValueKind == JsonValueKind.Number)
                        numero = np.GetInt32();
                    if (el.TryGetProperty("status", out var sp) && sp.ValueKind == JsonValueKind.String)
                        status = sp.GetString() ?? string.Empty;
                    if (el.TryGetProperty("controladoraId", out var cp) && cp.ValueKind == JsonValueKind.String)
                        controladoraId = cp.GetString();
                }

                if (numero < 0 || numero > 9999)
                    return IPCResponse.CreateError("Número de comanda inválido.", message.RequestId);

                if (status != "LIBERADA" && status != "BLOQUEADA")
                    return IPCResponse.CreateError("Status inválido. Use LIBERADA ou BLOQUEADA.", message.RequestId);

                await _logService.RegistrarEventoAsync(numero.ToString("D3"), status, controladoraId, false, null);

                return IPCResponse.CreateSuccess(new { updated = true }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[UpdateXmlComandaStatusHandler] Erro: {ex.Message}");
                return IPCResponse.CreateSuccess(new { updated = false, error = ex.Message }, message.RequestId);
            }
        }

        private sealed class XmlEventLogService : BaseService
        {
            public async Task RegistrarEventoAsync(string numeroComanda, string statusRecebido, string? controladoraId, bool relayAcionado, string? rawXml)
            {
                using var conn = await CreateConnectionAsync();
                using var cmd = new SqlCommand(
                    "INSERT INTO xml_eventos_log (numero_comanda, status_recebido, controladora_id, relay_acionado, raw_xml) " +
                    "VALUES (@numero, @status, @ctrlId, @relay, @xml)", conn);
                cmd.Parameters.AddWithValue("@numero", numeroComanda);
                cmd.Parameters.AddWithValue("@status", statusRecebido);
                cmd.Parameters.AddWithValue("@ctrlId", (object?)controladoraId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@relay", relayAcionado);
                cmd.Parameters.AddWithValue("@xml", (object?)rawXml ?? DBNull.Value);
                await cmd.ExecuteNonQueryAsync();
            }
        }
    }
}
