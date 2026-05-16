using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services;
using comandasXml.Services.ComandaServices;

namespace comandasXml.IPC.Handlers.Comandas
{
    /// <summary>
    /// Handler para salvar XML da comanda na pasta de rede.
    /// Aguarda a conclusão real da escrita antes de retornar.
    /// Se o params de rollback forem fornecidos e a escrita falhar definitivamente,
    /// reverte a operação no banco de dados.
    /// </summary>
    public class SaveComandaXmlHandler : IIPCHandler
    {
        private readonly XmlGeneratorService _xmlGeneratorService;
        private readonly AppSettingsService _appSettingsService;
        private readonly ComandaFisicaService? _comandaFisicaService;

        public string ActionName => "save-comanda-xml";

        public SaveComandaXmlHandler(
            XmlGeneratorService xmlGeneratorService,
            AppSettingsService appSettingsService,
            ComandaFisicaService? comandaFisicaService = null)
        {
            _xmlGeneratorService = xmlGeneratorService;
            _appSettingsService = appSettingsService;
            _comandaFisicaService = comandaFisicaService;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                if (message.Data == null)
                    return IPCResponse.CreateError("Dados não informados", message.RequestId);

                JsonElement dataElement;
                if (message.Data is JsonElement element)
                    dataElement = element;
                else
                {
                    var dataJson = message.Data.ToString() ?? "{}";
                    dataElement = JsonSerializer.Deserialize<JsonElement>(dataJson);
                }

                if (!dataElement.TryGetProperty("numeroComanda", out var numeroElement))
                    return IPCResponse.CreateError("Número da comanda não informado", message.RequestId);

                if (!dataElement.TryGetProperty("evento", out var eventoElement))
                    return IPCResponse.CreateError("Evento não informado", message.RequestId);

                int numeroComanda = numeroElement.GetInt32();
                string evento = eventoElement.GetString() ?? "";

                if (evento != "L" && evento != "C")
                    return IPCResponse.CreateError("Evento inválido. Use 'L' (Liberado) ou 'C' (Bloqueado)", message.RequestId);

                // Parâmetros opcionais de rollback
                int? rollbackNumeroCartao = null;
                int? rollbackUsuarioId = null;
                string? rollbackOperacao = null;

                if (dataElement.TryGetProperty("rollbackNumeroCartao", out var rbCartaoEl) &&
                    rbCartaoEl.ValueKind == JsonValueKind.Number)
                    rollbackNumeroCartao = rbCartaoEl.GetInt32();

                if (dataElement.TryGetProperty("rollbackUsuarioId", out var rbUsuarioEl) &&
                    rbUsuarioEl.ValueKind == JsonValueKind.Number)
                    rollbackUsuarioId = rbUsuarioEl.GetInt32();

                if (dataElement.TryGetProperty("rollbackOperacao", out var rbOpEl) &&
                    rbOpEl.ValueKind == JsonValueKind.String)
                    rollbackOperacao = rbOpEl.GetString();

                bool hasRollbackParams = rollbackNumeroCartao.HasValue
                    && rollbackUsuarioId.HasValue
                    && !string.IsNullOrEmpty(rollbackOperacao)
                    && _comandaFisicaService != null;

                // Verificar se a exportação de XML pelos terminais está habilitada
                bool exportEnabled = true;
                try { exportEnabled = await _appSettingsService.GetEnableTerminalXmlExportAsync(); } catch { }

                if (!exportEnabled)
                {
                    return IPCResponse.CreateSuccess(new
                    {
                        numeroComanda,
                        evento,
                        skipped = true,
                        rolledBack = false,
                        message = "Exportação de XML desabilitada nas configurações"
                    }, message.RequestId);
                }

                Console.WriteLine($"[SaveComandaXmlHandler] Salvando XML: Comanda {numeroComanda}, Evento {evento}");

                var (configSuccess, pastaXml, _) = await _appSettingsService.GetXmlFolderPathAsync();

                if (!configSuccess || string.IsNullOrWhiteSpace(pastaXml))
                {
                    const string configError = "Pasta XML não configurada";
                    LoggerService.Error(new InvalidOperationException(configError),
                        $"[SaveComandaXmlHandler] Pasta XML não configurada — comanda {numeroComanda}, evento {evento}");

                    bool rolledBackOnConfig = await TentarRollbackAsync(
                        hasRollbackParams, rollbackNumeroCartao, rollbackUsuarioId, rollbackOperacao, numeroComanda);

                    return IPCResponse.CreateError(configError, message.RequestId,
                        rolledBackOnConfig ? "XML_PATH_NOT_CONFIGURED_ROLLED_BACK" : "XML_PATH_NOT_CONFIGURED");
                }

                // Escrever XML de forma síncrona (aguarda conclusão real)
                var (writeSuccess, writeMessage, filePath) = await _xmlGeneratorService.WriteXmlDirectAsync(
                    numeroComanda, evento, pastaXml);

                if (!writeSuccess)
                {
                    LoggerService.Error(new IOException(writeMessage),
                        $"[SaveComandaXmlHandler] Falha definitiva ao gravar XML — comanda {numeroComanda}, evento {evento}, pasta {pastaXml}: {writeMessage}");

                    bool rolledBack = await TentarRollbackAsync(
                        hasRollbackParams, rollbackNumeroCartao, rollbackUsuarioId, rollbackOperacao, numeroComanda);

                    string userMsg = rolledBack
                        ? $"Erro ao gerar XML ({writeMessage}). Operação revertida no banco."
                        : writeMessage;

                    return IPCResponse.CreateError(userMsg, message.RequestId,
                        rolledBack ? "XML_WRITE_FAILED_ROLLED_BACK" : "XML_WRITE_FAILED");
                }

                Console.WriteLine($"[SaveComandaXmlHandler] XML salvo: {filePath}");

                return IPCResponse.CreateSuccess(new
                {
                    numeroComanda,
                    evento,
                    fileName = _xmlGeneratorService.GetXmlFileName(numeroComanda, evento),
                    filePath,
                    rolledBack = false,
                    message = writeMessage
                }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SaveComandaXmlHandler] Erro inesperado: {ex.Message}");
                LoggerService.Error(ex, "[SaveComandaXmlHandler] Erro inesperado no handler");
                return IPCResponse.CreateError($"Erro ao salvar XML: {ex.Message}", message.RequestId);
            }
        }

        private async Task<bool> TentarRollbackAsync(
            bool hasRollbackParams,
            int? rollbackNumeroCartao,
            int? rollbackUsuarioId,
            string? rollbackOperacao,
            int numeroComanda)
        {
            if (!hasRollbackParams) return false;

            try
            {
                if (rollbackOperacao == "bloqueio")
                {
                    await _comandaFisicaService!.LiberarPorCartaoAsync(rollbackNumeroCartao!.Value, rollbackUsuarioId!.Value, 0);
                    Console.WriteLine($"[SaveComandaXmlHandler] ROLLBACK OK: comanda #{rollbackNumeroCartao.Value:D3} revertida para LIBERADA");
                    LoggerService.Error(new Exception("XML write failure triggered rollback"),
                        $"[SaveComandaXmlHandler] Rollback de bloqueio executado — comanda #{rollbackNumeroCartao.Value:D3} voltou para LIBERADA");
                    return true;
                }

                if (rollbackOperacao == "liberacao")
                {
                    await _comandaFisicaService!.BloquearPorCartaoAsync(rollbackNumeroCartao!.Value, rollbackUsuarioId!.Value);
                    Console.WriteLine($"[SaveComandaXmlHandler] ROLLBACK OK: comanda #{rollbackNumeroCartao.Value:D3} revertida para BLOQUEADA");
                    LoggerService.Error(new Exception("XML write failure triggered rollback"),
                        $"[SaveComandaXmlHandler] Rollback de liberação executado — comanda #{rollbackNumeroCartao.Value:D3} voltou para BLOQUEADA");
                    return true;
                }
            }
            catch (Exception rollbackEx)
            {
                Console.WriteLine($"[SaveComandaXmlHandler] ROLLBACK FALHOU para comanda #{rollbackNumeroCartao:D3}: {rollbackEx.Message}");
                LoggerService.Error(rollbackEx,
                    $"[SaveComandaXmlHandler] CRÍTICO: rollback falhou — comanda #{rollbackNumeroCartao:D3} pode estar em estado inconsistente");
            }

            return false;
        }
    }
}
