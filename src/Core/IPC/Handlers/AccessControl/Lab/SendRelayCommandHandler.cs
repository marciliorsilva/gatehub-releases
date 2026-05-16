using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services.AccessControl.Lab;

namespace comandasXml.IPC.Handlers.AccessControl.Lab
{
    /// <summary>
    /// Handler IPC: envia um comando de relé via UDP para a controladora.
    /// Ação: "ac-relay-send"
    ///
    /// Payload: { controllerId: string, relay: 1|2, action: "on"|"off"|"pulse", tempoRelay?: number }
    /// Resposta: { controllerId, relay, action, tempoRelay }
    /// </summary>
    public class SendRelayCommandHandler : IIPCHandler
    {
        private readonly TurnstileSessionManager _manager;

        public string ActionName => "ac-relay-send";

        public SendRelayCommandHandler(TurnstileSessionManager manager)
        {
            _manager = manager;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                string? controllerId = null;
                int     relay        = 0;
                string  action       = "pulse";
                int     tempoRelay   = 0;

                if (message.Data is JsonElement el && el.ValueKind == JsonValueKind.Object)
                {
                    if (el.TryGetProperty("controllerId", out var cid) && cid.ValueKind == JsonValueKind.String)
                        controllerId = cid.GetString();
                    if (el.TryGetProperty("relay", out var r) && r.ValueKind == JsonValueKind.Number)
                        relay = r.GetInt32();
                    if (el.TryGetProperty("action", out var act) && act.ValueKind == JsonValueKind.String)
                        action = act.GetString() ?? "pulse";
                    if (el.TryGetProperty("tempoRelay", out var t) && t.ValueKind == JsonValueKind.Number)
                        tempoRelay = t.GetInt32();
                }

                if (string.IsNullOrWhiteSpace(controllerId))
                    return IPCResponse.CreateError("controllerId é obrigatório.", message.RequestId);
                if (relay != 1 && relay != 2)
                    return IPCResponse.CreateError("relay deve ser 1 ou 2.", message.RequestId);
                if (action != "on" && action != "off" && action != "pulse")
                    return IPCResponse.CreateError("action deve ser 'on', 'off' ou 'pulse'.", message.RequestId);

                await _manager.SendRelayCommandAsync(controllerId, relay, action, tempoRelay);

                return IPCResponse.CreateSuccess(new
                {
                    controllerId,
                    relay,
                    action,
                    tempoRelay,
                }, message.RequestId);
            }
            catch (Exception ex)
            {
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }
}
