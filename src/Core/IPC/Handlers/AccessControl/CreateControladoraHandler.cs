using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Models;
using comandasXml.Services.AccessControl;

namespace comandasXml.IPC.Handlers.AccessControl
{
    public class CreateControladoraHandler : IIPCHandler
    {
        private readonly ControladoraAcessoService _service;

        public string ActionName => "ac-controladora-create";

        public CreateControladoraHandler(ControladoraAcessoService service) => _service = service;

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                if (message.Data is not JsonElement el || el.ValueKind != JsonValueKind.Object)
                    return IPCResponse.CreateError("Payload inválido.", message.RequestId);

                var c = new ControladoraAcesso();

                if (el.TryGetProperty("id",               out var id)  && id.ValueKind  == JsonValueKind.String)
                    c.Id = id.GetString() ?? string.Empty;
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

                var created = await _service.CreateAsync(c);

                return IPCResponse.CreateSuccess(new
                {
                    id               = created.Id,
                    descricao        = created.Descricao,
                    ipAddress        = created.Ip,
                    udpPort          = created.PortaUdp,
                    tcp1Port         = created.PortaTcp1,
                    tcp2Port         = created.PortaTcp2,
                    tipoLeitora      = created.Leitora,
                    tipoAcesso       = created.TipoAcesso,
                    relayAcesso      = created.RelayAcesso,
                    relayRetroAcesso = created.RelayRetroAcesso,
                    tempoRelay       = created.TempoRelaySegundos,
                }, message.RequestId);
            }
            catch (Exception ex)
            {
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }
}
