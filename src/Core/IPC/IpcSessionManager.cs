namespace comandasXml.IPC
{
    /// <summary>
    /// Stub de autorização IPC. MH Controladoras não tem autenticação — todas as actions são permitidas.
    /// </summary>
    public sealed class IpcSessionManager
    {
        public static readonly IpcSessionManager Instance = new();

        public (bool allowed, string? reason) Authorize(string? sessionId, string action) => (true, null);
    }
}
