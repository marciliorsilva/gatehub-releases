using System.Data.SqlClient;
using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services.Base;

namespace comandasXml.IPC.Handlers.AccessControl
{
    /// <summary>
    /// Atualiza o status_atual da comanda no banco quando um XML de catraca é processado.
    ///
    /// Ação: "ac-xml-update-status"
    /// Payload: { comandaNumero: number, status: "LIBERADA" | "BLOQUEADA" }
    /// Resposta: { updated: bool }
    /// </summary>
    public class UpdateXmlComandaStatusHandler : IIPCHandler, IDisposable
    {
        private readonly UpdateXmlStatusService _service = new();

        public string ActionName => "ac-xml-update-status";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                int    numero = -1;
                string status = string.Empty;

                if (message.Data is JsonElement el && el.ValueKind == JsonValueKind.Object)
                {
                    if (el.TryGetProperty("comandaNumero", out var np) && np.ValueKind == JsonValueKind.Number)
                        numero = np.GetInt32();
                    if (el.TryGetProperty("status", out var sp) && sp.ValueKind == JsonValueKind.String)
                        status = sp.GetString() ?? string.Empty;
                }

                if (numero < 0 || numero > 999)
                    return IPCResponse.CreateError("Número de comanda inválido.", message.RequestId);

                if (status != "LIBERADA" && status != "BLOQUEADA")
                    return IPCResponse.CreateError("Status inválido. Use LIBERADA ou BLOQUEADA.", message.RequestId);

                var updated = await _service.AtualizarStatusPorNumeroAsync(numero, status);

                return IPCResponse.CreateSuccess(new { updated }, message.RequestId);
            }
            catch (Exception ex)
            {
                // Falha silenciosa — não bloqueia exibição do evento no frontend
                Console.WriteLine($"[UpdateXmlComandaStatusHandler] Erro ao atualizar status: {ex.Message}");
                return IPCResponse.CreateSuccess(new { updated = false, error = ex.Message }, message.RequestId);
            }
        }

        public void Dispose() => _service?.Dispose();

        // ── Serviço interno ───────────────────────────────────────────────────────
        private sealed class UpdateXmlStatusService : BaseService, IDisposable
        {
            public async Task<bool> AtualizarStatusPorNumeroAsync(int numero, string status)
            {
                using var conn = await CreateConnectionAsync();

                // Verifica se cartao_fisico tem coluna disponivel
                bool hasDisponivel;
                using (var chk = new SqlCommand(
                    "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS " +
                    "WHERE TABLE_NAME='cartao_fisico' AND COLUMN_NAME='disponivel'", conn))
                    hasDisponivel = (int)await chk.ExecuteScalarAsync() > 0;

                // Quando a comanda é liberada via XML externo, fecha registros órfãos em
                // comanda_uso antes de atualizar o status — evita que o próximo bloqueio
                // encontre data_saida IS NULL e rejeite com "uso ativo" indevidamente.
                if (status == "LIBERADA")
                {
                    using var cmdFinalizar = new SqlCommand(@"
                        UPDATE comanda_uso
                        SET    data_saida  = GETDATE(),
                               status      = 'FINALIZADO'
                        WHERE  data_saida IS NULL
                          AND  comanda_id IN (SELECT id FROM comanda WHERE numero = @numero)", conn);
                    cmdFinalizar.Parameters.AddWithValue("@numero", numero);
                    await cmdFinalizar.ExecuteNonQueryAsync();
                }

                // Atualiza comanda — reativa se estava inativo (ativo=0)
                int rows;
                using (var cmd = new SqlCommand(
                    "UPDATE comanda SET status_atual=@status, ativo=1, atualizado_em=GETDATE() WHERE numero=@numero", conn))
                {
                    cmd.Parameters.AddWithValue("@numero", numero);
                    cmd.Parameters.AddWithValue("@status", status);
                    rows = await cmd.ExecuteNonQueryAsync();
                }

                if (rows == 0) return false;

                // Reativa cartao_fisico associado (mesmo se ativo/disponivel estiverem zerados)
                var cartaoSql = hasDisponivel
                    ? "UPDATE cartao_fisico SET ativo=1, disponivel=1, atualizado_em=GETDATE() " +
                      "WHERE comanda_id IN (SELECT id FROM comanda WHERE numero=@numero)"
                    : "UPDATE cartao_fisico SET ativo=1, atualizado_em=GETDATE() " +
                      "WHERE comanda_id IN (SELECT id FROM comanda WHERE numero=@numero)";

                using (var cmd = new SqlCommand(cartaoSql, conn))
                {
                    cmd.Parameters.AddWithValue("@numero", numero);
                    await cmd.ExecuteNonQueryAsync();
                }

                return true;
            }

            public void Dispose() { }
        }
    }
}
