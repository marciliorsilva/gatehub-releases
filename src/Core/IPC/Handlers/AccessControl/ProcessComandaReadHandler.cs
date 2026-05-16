using System.Data.SqlClient;
using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services.Base;

namespace comandasXml.IPC.Handlers.AccessControl
{
    /// <summary>
    /// Registra em xml_eventos_log quando uma leitura de comanda é detectada pela catraca.
    ///
    /// Ação: "ac-comanda-auto-register"
    /// Payload: { comanda: number, controladoraId?: string }
    /// Resposta: { registered: bool, alreadyExisted: bool }
    /// </summary>
    public class ProcessComandaReadHandler : IIPCHandler
    {
        private readonly XmlEventLogService _logService = new();

        public string ActionName => "ac-comanda-auto-register";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                int    numero        = -1;
                string? controladoraId = null;

                if (message.Data is JsonElement el && el.ValueKind == JsonValueKind.Object)
                {
                    if (el.TryGetProperty("comanda", out var numProp) && numProp.ValueKind == JsonValueKind.Number)
                        numero = numProp.GetInt32();
                    if (el.TryGetProperty("controladoraId", out var cp) && cp.ValueKind == JsonValueKind.String)
                        controladoraId = cp.GetString();
                }

                if (numero < 0 || numero > 9999)
                    return IPCResponse.CreateError("Número de comanda inválido.", message.RequestId);

                await _logService.RegistrarEventoAsync(numero.ToString("D3"), "LIDA", controladoraId, false, null);

                return IPCResponse.CreateSuccess(
                    new { registered = true, alreadyExisted = false }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ProcessComandaReadHandler] Erro: {ex.Message}");
                return IPCResponse.CreateSuccess(
                    new { registered = false, alreadyExisted = false, error = ex.Message }, message.RequestId);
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
