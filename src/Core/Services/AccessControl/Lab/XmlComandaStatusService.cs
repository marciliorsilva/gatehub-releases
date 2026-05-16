using System.Data.SqlClient;
using comandasXml.Services.Base;

namespace comandasXml.Services.AccessControl.Lab
{
    /// <summary>
    /// Atualiza comanda_uso e comanda a partir de um evento XML externo (ORIGEM != INTERNA).
    /// Chamado diretamente pelo XmlMonitorService (backend) sem depender do frontend.
    /// </summary>
    public sealed class XmlComandaStatusService : BaseService
    {
        /// <summary>
        /// Processa um resultado de parse externo e atualiza o banco.
        /// EVENTO "C" → BLOQUEADA; EVENTO "L" → LIBERADA.
        /// </summary>
        public async Task ProcessExternalEventAsync(XmlParseResult result)
        {
            if (!result.Success || result.IsInternal) return;

            var status = result.Evento.ToUpperInvariant() switch
            {
                "C" => "BLOQUEADA",
                "L" => "LIBERADA",
                _   => null,
            };

            if (status == null)
            {
                LoggerService.Warning($"[XmlComandaStatus] Evento desconhecido '{result.Evento}' — ignorado.");
                return;
            }

            if (!int.TryParse(result.ComandaId.TrimStart('0'), out int numero) || numero < 0 || numero > 9999)
            {
                LoggerService.Warning($"[XmlComandaStatus] ComandaId inválido '{result.ComandaId}' — ignorado.");
                return;
            }

            try
            {
                var updated = await AtualizarStatusPorNumeroAsync(numero, status);
                LoggerService.Operational("XmlMonitor",
                    updated
                        ? $"XML externo: comanda {numero:D3} → {status} (backend)"
                        : $"XML externo: comanda {numero:D3} não encontrada (status={status})",
                    correlationId: Path.GetFileName(result.FilePath));
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, $"[XmlComandaStatus] Erro ao atualizar comanda {numero} via XML externo.");
            }
        }

        // -1 = não verificado, 0 = coluna ausente, 1 = coluna presente
        private static volatile int _cachedHasDisponivel = -1;

        private async Task<bool> CheckHasDisponivel(SqlConnection conn)
        {
            if (_cachedHasDisponivel != -1)
                return _cachedHasDisponivel == 1;

            using var chk = new SqlCommand(
                "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS " +
                "WHERE TABLE_NAME='cartao_fisico' AND COLUMN_NAME='disponivel'", conn);
            var result = (int)await chk.ExecuteScalarAsync() > 0 ? 1 : 0;
            _cachedHasDisponivel = result;
            return result == 1;
        }

        private async Task<bool> AtualizarStatusPorNumeroAsync(int numero, string status)
        {
            using var conn = await CreateConnectionAsync();

            // DDL check fora da transação: idempotente e resultado é cacheado estaticamente
            bool hasDisponivel = await CheckHasDisponivel(conn);

            using var tx = conn.BeginTransaction(System.Data.IsolationLevel.ReadCommitted);
            try
            {
                if (status == "LIBERADA")
                {
                    using var cmdFinalizar = new SqlCommand(@"
                        UPDATE comanda_uso
                        SET    data_saida = GETDATE(),
                               status     = 'FINALIZADO'
                        WHERE  data_saida IS NULL
                          AND  comanda_id IN (SELECT id FROM comanda WHERE numero = @numero)", conn, tx)
                    { CommandTimeout = 30 };
                    cmdFinalizar.Parameters.AddWithValue("@numero", numero);
                    await cmdFinalizar.ExecuteNonQueryAsync();
                }

                int rows;
                using (var cmd = new SqlCommand(
                    "UPDATE comanda SET status_atual=@status, ativo=1, atualizado_em=GETDATE() WHERE numero=@numero",
                    conn, tx) { CommandTimeout = 30 })
                {
                    cmd.Parameters.AddWithValue("@numero", numero);
                    cmd.Parameters.AddWithValue("@status", status);
                    rows = await cmd.ExecuteNonQueryAsync();
                }

                if (rows == 0)
                {
                    tx.Rollback();
                    return false;
                }

                var cartaoSql = hasDisponivel
                    ? "UPDATE cartao_fisico SET ativo=1, disponivel=1, atualizado_em=GETDATE() " +
                      "WHERE comanda_id IN (SELECT id FROM comanda WHERE numero=@numero)"
                    : "UPDATE cartao_fisico SET ativo=1, atualizado_em=GETDATE() " +
                      "WHERE comanda_id IN (SELECT id FROM comanda WHERE numero=@numero)";

                using (var cmd = new SqlCommand(cartaoSql, conn, tx) { CommandTimeout = 30 })
                {
                    cmd.Parameters.AddWithValue("@numero", numero);
                    await cmd.ExecuteNonQueryAsync();
                }

                tx.Commit();
                return true;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }
    }
}
