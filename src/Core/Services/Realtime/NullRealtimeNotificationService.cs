namespace comandasXml.Services.Realtime
{
    public class NullRealtimeNotificationService : IRealtimeNotificationService
    {
        public void NotifyComandaStatusChanged(int comandaId, int numeroComanda, string newStatus, string origin) { }
    }
}
