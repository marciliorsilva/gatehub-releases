using comandasXml.Services.Realtime;

namespace comandasXml.IPC.Handlers.Realtime
{
    public class GetRealtimeStatusHandler : IIPCHandler
    {
        private readonly RealtimeCoordinator _coordinator;

        public string ActionName => IPCActions.GET_REALTIME_STATUS;

        public GetRealtimeStatusHandler(RealtimeCoordinator coordinator)
        {
            _coordinator = coordinator;
        }

        public Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            var status = _coordinator.GetStatus();
            return Task.FromResult(IPCResponse.CreateSuccess(status, message.RequestId));
        }
    }
}
