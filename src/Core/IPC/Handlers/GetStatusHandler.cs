using comandasXml.IPC;
using System.Reflection;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Handler para a ação "getStatus"
    /// Retorna informações de status da aplicação.
    /// A versão é lida diretamente do assembly, cujo valor vem de
    /// &lt;InformationalVersion&gt; não .csproj — fonte única de verdade.
    /// </summary>
    public class GetStatusHandler : IIPCHandler
    {
        public string ActionName => "getStatus";

        // Versão lida uma única vez do assembly ao carregar a classe
        private static readonly string AppVersion = GetAppVersion();

        private static string GetAppVersion()
        {
            var asm = Assembly.GetExecutingAssembly();
            // InformationalVersion pode conter sufixo de commit "+abcdef..." gerado pelo SDK.
            // Retornamos apenas a parte antes do '+', ex: "2.3.1+abc" → "2.3.1"
            var informational = asm
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
                ?.InformationalVersion;

            if (!string.IsNullOrWhiteSpace(informational))
            {
                var plusIdx = informational.IndexOf('+');
                return plusIdx >= 0 ? informational[..plusIdx] : informational;
            }

            // Fallback para AssemblyVersion numérica (major.minor.patch)
            return asm.GetName().Version?.ToString(3) ?? "0.0.0";
        }

        public Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            var statusData = new
            {
                appName = "MH ACESSO - Sistema de Comandas",
                version = AppVersion,
                status = "running",
                uptime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                environment = "production",
                features = new[]
                {
                    "webview2",
                    "ipc-communication",
                    "win32-native"
                }
            };

            var response = IPCResponse.CreateSuccess(statusData, message.RequestId);
            return Task.FromResult(response);
        }
    }
}

