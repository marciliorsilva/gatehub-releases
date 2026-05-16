using comandasXml.IPC;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Handler para fechar a aplicao
    /// </summary>
    public class CloseApplicationHandler : IIPCHandler
    {
        public string ActionName => "close-application";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[CloseApplicationHandler] Fechando aplicao...");

                // Aguardar um pouco para garantir que a resposta seja enviada
                await Task.Delay(500);

                // Fechar aplicao
                Environment.Exit(0);

                // Nunca chegar aqui, mas retornar para compilar
                return IPCResponse.CreateSuccess(
                    new { message = "Aplicao fechada" },
                    message.RequestId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CloseApplicationHandler] Erro: {ex.Message}");
                return IPCResponse.CreateError(
                    ex.Message,
                    message.RequestId
                );
            }
        }
    }
}
