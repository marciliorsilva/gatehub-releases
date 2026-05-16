using comandasXml.Services.Realtime;

namespace comandasXml.IPC.Handlers.Realtime
{
    public class StartRealtimeHandler : IIPCHandler
    {
        private readonly RealtimeCoordinator _coordinator;

        public string ActionName => IPCActions.START_REALTIME;

        public StartRealtimeHandler(RealtimeCoordinator coordinator)
        {
            _coordinator = coordinator;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                await _coordinator.StartAsync();
                return IPCResponse.CreateSuccess(_coordinator.GetStatus(), message.RequestId);
            }
            catch (Exception ex)
            {
                return IPCResponse.CreateError(ex.Message, message.RequestId, "START_REALTIME_ERROR");
            }
        }
    }
}
