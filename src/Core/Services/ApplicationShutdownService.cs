namespace comandasXml.Services
{
    public enum ApplicationExitReason
    {
        UserExit,
        FutureUpdate
    }

    /// <summary>
    /// Centraliza a preparacao para encerramento real da aplicacao.
    /// O fechamento normal pelo X continua sendo tratado pelo tray; este servico
    /// deve ser usado apenas quando o processo realmente vai sair.
    /// </summary>
    public static class ApplicationShutdownService
    {
        public static async Task PrepareForApplicationExitAsync(
            ApplicationExitReason reason,
            Func<Task>? stopRuntimeAsync = null)
        {
            LoggerService.Info($"[ApplicationShutdown] Preparando encerramento real. Reason={reason}");

            try
            {
                if (stopRuntimeAsync != null)
                {
                    await stopRuntimeAsync();
                }

                LoggerService.Info($"[ApplicationShutdown] Preparacao de encerramento concluida. Reason={reason}");
            }
            catch (Exception ex)
            {
                LoggerService.Error(ex, $"[ApplicationShutdown] Erro durante preparacao de encerramento. Reason={reason}");
            }
        }
    }
}
