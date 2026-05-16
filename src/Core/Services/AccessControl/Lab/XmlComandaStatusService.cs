using System.Data.SqlClient;
using comandasXml.Services.Base;

namespace comandasXml.Services.AccessControl.Lab
{
    /// <summary>
    /// Registra eventos XML externos em xml_eventos_log.
    /// Chamado diretamente pelo XmlMonitorService (backend) sem depender do frontend.
    /// </summary>
    public sealed class XmlComandaStatusService : BaseService
    {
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

            try
            {
                await RegistrarEventoAsync(result.ComandaId, status, null, false, null);
                LoggerService.Operational("XmlMonitor",
                    $"XML externo: comanda {result.ComandaId} → {status} (log registrado)",
                    correlationId: Path.GetFileName(result.FilePath));
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, $"[XmlComandaStatus] Erro ao registrar evento para comanda {result.ComandaId}.");
            }
        }

        private async Task RegistrarEventoAsync(string numeroComanda, string statusRecebido, string? controladoraId, bool relayAcionado, string? rawXml)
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
