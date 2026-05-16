using comandasXml.Services.Realtime;

namespace comandasXml.IPC.Handlers.Realtime
{
    public class StopRealtimeHandler : IIPCHandler
    {
        private readonly RealtimeCoordinator _coordinator;

        public string ActionName => IPCActions.STOP_REALTIME;

        public StopRealtimeHandler(RealtimeCoordinator coordinator)
        {
            _coordinator = coordinator;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                await _coordinator.StopAsync();
                return IPCResponse.CreateSuccess(_coordinator.GetStatus(), message.RequestId);
            }
            catch (Exception ex)
            {
                return IPCResponse.CreateError(ex.Message, message.RequestId, "STOP_REALTIME_ERROR");
            }
        }
    }
}
