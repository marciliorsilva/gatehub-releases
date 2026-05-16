using comandasXml.IPC;

namespace comandasXml.IPC.Handlers
{
    /// <summary>
    /// Interface base para handlers de ações IPC
    /// </summary>
    public interface IIPCHandler
    {
        /// <summary>
        /// Nome da ação que este handler processa
        /// </summary>
        string ActionName { get; }

        /// <summary>
        /// Processa a mensagem IPC e retorna uma resposta
        /// </summary>
        Task<IPCResponse> HandleAsync(IPCMessage message);
    }
}

