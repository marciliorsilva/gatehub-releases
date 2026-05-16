using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Models;
using comandasXml.Services.AccessControl;
using comandasXml.Services.AccessControl.Lab;

namespace comandasXml.IPC.Handlers.AccessControl
{
    public class UpdateControladoraHandler : IIPCHandler
    {
        private readonly ControladoraAcessoService _service;
        private readonly TurnstileSessionManager   _sessionManager;

        public string ActionName => "ac-controladora-update";

        public UpdateControladoraHandler(ControladoraAcessoService service, TurnstileSessionManager sessionManager)
        {
            _service        = service;
            _sessionManager = sessionManager;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                if (message.Data is not JsonElement el || el.ValueKind != JsonValueKind.Object)
                    return IPCResponse.CreateError("Payload inválido.", message.RequestId);

                string? id = null;
                if (el.TryGetProperty("id", out var idProp) && idProp.ValueKind == JsonValueKind.String)
                    id = idProp.GetString();

                if (string.IsNullOrWhiteSpace(id))
                    return IPCResponse.CreateError("id é obrigatório.", message.RequestId);

                // Bloquear edição se o servidor estiver ativo
                var status = _sessionManager.GetStatus(id);
                if (status.Running)
                    return IPCResponse.CreateError(
                        "Não é possível editar uma controladora com servidor ativo. Pare o servidor antes de editar.",
                        message.RequestId);

                var c = new ControladoraAcesso { Id = id };

                if (el.TryGetProperty("descricao",        out var desc) && desc.ValueKind == JsonValueKind.String)
                    c.Descricao = desc.GetString() ?? string.Empty;
                if (el.TryGetProperty("ipAddress",        out var ip)  && ip.ValueKind  == JsonValueKind.String)
                    c.Ip = ip.GetString() ?? string.Empty;
                if (el.TryGetProperty("udpPort",          out var udp) && udp.ValueKind == JsonValueKind.Number)
                    c.PortaUdp = udp.GetInt32();
                if (el.TryGetProperty("tcp1Port",         out var t1)  && t1.ValueKind  == JsonValueKind.Number)
                    c.PortaTcp1 = t1.GetInt32();
                if (el.TryGetProperty("tcp2Port",         out var t2)  && t2.ValueKind  == JsonValueKind.Number)
                    c.PortaTcp2 = t2.GetInt32();
                if (el.TryGetProperty("tipoLeitora",      out var tl)  && tl.ValueKind  == JsonValueKind.String)
                    c.Leitora = tl.GetString() ?? "LEITOR_CARTAO";
                if (el.TryGetProperty("tipoAcesso",       out var ta)  && ta.ValueKind  == JsonValueKind.String)
                    c.TipoAcesso = ta.GetString() ?? "ENTRADA";
                if (el.TryGetProperty("relayAcesso",      out var ra)  && ra.ValueKind  == JsonValueKind.String)
                    c.RelayAcesso = ra.GetString() ?? string.Empty;
                if (el.TryGetProperty("relayRetroAcesso", out var rr)  && rr.ValueKind  == JsonValueKind.String)
                    c.RelayRetroAcesso = rr.GetString() ?? string.Empty;
                if (el.TryGetProperty("tempoRelay",       out var tr)  && tr.ValueKind  == JsonValueKind.Number)
                    c.TempoRelaySegundos = tr.GetInt32();

                var updated = await _service.UpdateAsync(c);
                if (!updated)
                    return IPCResponse.CreateError("Controladora não encontrada.", message.RequestId);

                return IPCResponse.CreateSuccess(new { id, updated = true }, message.RequestId);
            }
            catch (Exception ex)
            {
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }
}
