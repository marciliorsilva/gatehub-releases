using comandasXml.Services;

namespace comandasXml.IPC.Handlers.Startup
{
    public sealed class CheckStartupDependenciesHandler : IIPCHandler
    {
        private readonly DependencyService _dependencyService;

        public CheckStartupDependenciesHandler(DependencyService dependencyService)
        {
            _dependencyService = dependencyService;
        }

        public string ActionName => IPCActions.CHECK_STARTUP_DEPENDENCIES;

        public Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            var result = _dependencyService.CheckStartupDependencies();
            return Task.FromResult(IPCResponse.CreateSuccess(result, message.RequestId));
        }
    }

    public sealed class EnsureStartupDependenciesHandler : IIPCHandler
    {
        private readonly DependencyService _dependencyService;

        public EnsureStartupDependenciesHandler(DependencyService dependencyService)
        {
            _dependencyService = dependencyService;
        }

        public string ActionName => IPCActions.ENSURE_STARTUP_DEPENDENCIES;

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            var result = await _dependencyService.EnsureStartupDependenciesAsync();
            return IPCResponse.CreateSuccess(result, message.RequestId);
        }
    }
}
