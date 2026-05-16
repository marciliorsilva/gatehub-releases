using System.Data.SqlClient;
using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services.Base;
using comandasXml.Services.ComandaServices;

namespace comandasXml.IPC.Handlers.AccessControl
{
    /// <summary>
    /// Ao detectar uma leitura de comanda pela catraca, garante que o par
    /// comanda + cartao_fisico existe e está ativo no banco.
    ///
    /// Casos tratados:
    ///   1. cartao ativo=1 → já existe, retorna alreadyExisted
    ///   2. cartao ativo=0 → reativa cartao + comanda (caso de exclusão prévia)
    ///   3. cartao não existe → cria par novo via ComandaFisicaService
    ///
    /// Ação: "ac-comanda-auto-register"
    /// Payload: { comanda: number }
    /// Resposta: { registered, alreadyExisted, reactivated? }
    /// </summary>
    public class ProcessComandaReadHandler : IIPCHandler
    {
        private readonly ComandaFisicaService _fisicaService;
        private readonly AutoRegisterService  _autoService = new();

        public string ActionName => "ac-comanda-auto-register";

        public ProcessComandaReadHandler(ComandaFisicaService fisicaService)
        {
            _fisicaService = fisicaService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                int numero = -1;
                if (message.Data is JsonElement el && el.ValueKind == JsonValueKind.Object)
                    if (el.TryGetProperty("comanda", out var numProp) && numProp.ValueKind == JsonValueKind.Number)
                        numero = numProp.GetInt32();

                if (numero < 0 || numero > 999)
                    return IPCResponse.CreateError("Número de comanda inválido.", message.RequestId);

                var check = await _autoService.CheckAsync(numero);

                // Caso 1: par já existe e está totalmente ativo
                if (check.AtivoExists)
                {
                    var st = await _autoService.GetStatusAtualAsync(numero);
                    return IPCResponse.CreateSuccess(
                        new { registered = false, alreadyExisted = true, statusAtual = st }, message.RequestId);
                }

                // Caso 2: par existe mas foi excluído ou tem colunas zeradas — reativar
                if (check.InativoCartaoId != null)
                {
                    await _autoService.ReativarAsync(check.InativoCartaoId.Value, check.InativoComandaId, check.HasDisponivel);
                    Console.WriteLine($"[ProcessComandaReadHandler] Cartão/comanda #{numero:D3} reativado.");
                    return IPCResponse.CreateSuccess(
                        new { registered = true, alreadyExisted = false, reactivated = true, statusAtual = "LIBERADA" }, message.RequestId);
                }

                // Caso 3: não existe — criar novo par
                await _fisicaService.CriarComandaComCartaoAsync(numero, numero, "Auto-cadastro via catraca");
                Console.WriteLine($"[ProcessComandaReadHandler] Cartão/comanda #{numero:D3} criado.");
                return IPCResponse.CreateSuccess(
                    new { registered = true, alreadyExisted = false, statusAtual = "LIBERADA" }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ProcessComandaReadHandler] Erro ao auto-registrar comanda: {ex.Message}");
                return IPCResponse.CreateSuccess(
                    new { registered = false, alreadyExisted = false, error = ex.Message }, message.RequestId);
            }
        }

        // ── Serviço interno: queries com controle explícito de ativo + disponivel ──

        private sealed class AutoRegisterService : BaseService
        {
            // (ativoExists, inativoCartaoId, inativoComandaId, hasDisponivel)
            public async Task<(bool AtivoExists, int? InativoCartaoId, int? InativoComandaId, bool HasDisponivel)> CheckAsync(int numero)
            {
                using var conn = await CreateConnectionAsync();

                // Verifica quais colunas de controle existem em cartao_fisico
                bool hasAtivo = false, hasDisponivel = false;
                using (var cmd = new SqlCommand(
                    "SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS " +
                    "WHERE TABLE_NAME='cartao_fisico' AND COLUMN_NAME IN ('ativo','disponivel')", conn))
                using (var r = await cmd.ExecuteReaderAsync())
                    while (await r.ReadAsync())
                    {
                        var col = r.GetString(0);
                        if (col == "ativo")      hasAtivo      = true;
                        if (col == "disponivel") hasDisponivel = true;
                    }

                if (!hasAtivo && !hasDisponivel)
                {
                    // Tabela sem colunas de controle → trata todos como ativos
                    using var cmd = new SqlCommand(
                        "SELECT id, comanda_id FROM cartao_fisico WHERE numero_cartao = @n", conn);
                    cmd.Parameters.AddWithValue("@n", numero);
                    using var r = await cmd.ExecuteReaderAsync();
                    return (await r.ReadAsync(), null, null, false);
                }

                // Condição "totalmente ativo": todas as colunas existentes = 1
                var conds = new System.Collections.Generic.List<string>();
                if (hasAtivo)      conds.Add("ativo = 1");
                if (hasDisponivel) conds.Add("disponivel = 1");
                var activeWhere = string.Join(" AND ", conds);

                // Verifica registro totalmente ativo
                using (var cmd = new SqlCommand(
                    $"SELECT id, comanda_id FROM cartao_fisico WHERE numero_cartao = @n AND {activeWhere}", conn))
                {
                    cmd.Parameters.AddWithValue("@n", numero);
                    using var r = await cmd.ExecuteReaderAsync();
                    if (await r.ReadAsync()) return (true, null, null, hasDisponivel);
                }

                // Existe mas não está totalmente ativo → reativar
                using (var cmd = new SqlCommand(
                    "SELECT id, comanda_id FROM cartao_fisico WHERE numero_cartao = @n", conn))
                {
                    cmd.Parameters.AddWithValue("@n", numero);
                    using var r = await cmd.ExecuteReaderAsync();
                    if (await r.ReadAsync())
                    {
                        int cartaoId   = r.GetInt32(0);
                        int? comandaId = r.IsDBNull(1) ? null : r.GetInt32(1);
                        return (false, cartaoId, comandaId, hasDisponivel);
                    }
                }

                return (false, null, null, hasDisponivel);
            }

            public async Task<string?> GetStatusAtualAsync(int numero)
            {
                using var conn = await CreateConnectionAsync();
                using var cmd = new SqlCommand(
                    "SELECT TOP 1 status_atual FROM comanda WHERE numero = @n AND ativo = 1", conn);
                cmd.Parameters.AddWithValue("@n", numero);
                var result = await cmd.ExecuteScalarAsync();
                return result == DBNull.Value || result == null ? null : result.ToString();
            }

            public async Task ReativarAsync(int cartaoId, int? comandaId, bool hasDisponivel)
            {
                using var conn = await CreateConnectionAsync();

                var cartaoSql = hasDisponivel
                    ? "UPDATE cartao_fisico SET ativo=1, disponivel=1, atualizado_em=GETDATE() WHERE id=@id"
                    : "UPDATE cartao_fisico SET ativo=1, atualizado_em=GETDATE() WHERE id=@id";

                using (var cmd = new SqlCommand(cartaoSql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", cartaoId);
                    await cmd.ExecuteNonQueryAsync();
                }

                if (comandaId.HasValue)
                {
                    using var cmd = new SqlCommand(
                        "UPDATE comanda SET ativo=1, status_atual='LIBERADA', atualizado_em=GETDATE() WHERE id=@id", conn);
                    cmd.Parameters.AddWithValue("@id", comandaId.Value);
                    await cmd.ExecuteNonQueryAsync();
                }
            }
        }
    }
}
