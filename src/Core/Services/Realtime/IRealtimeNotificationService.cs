namespace comandasXml.Services.Realtime
{
    public interface IRealtimeNotificationService
    {
        void NotifyComandaStatusChanged(int comandaId, int numeroComanda, string newStatus, string origin);
    }
}
