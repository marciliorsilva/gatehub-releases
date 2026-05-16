using comandasXml.IPC;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Handler de teste para verificar comunicação IPC
    /// </summary>
    public class TestIpcHandler : IIPCHandler
    {
        public string ActionName => "testIpc";

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            Console.WriteLine("[TEST IPC] Handler chamado!");
            
            return await Task.FromResult(
                IPCResponse.CreateSuccess(
                    new
                    {
                        message = "IPC funcionando corretamente!",
                        timestamp = DateTime.Now,
                        received = message.Data
                    },
                    message.RequestId
                )
            );
        }
    }
}

