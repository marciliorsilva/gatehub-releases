using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Services.AccessControl;

namespace comandasXml.IPC.Handlers.AccessControl
{
    public class ListControladorasHandler : IIPCHandler
    {
        private readonly ControladoraAcessoService _service;

        public string ActionName => "ac-controladora-list";

        public ListControladorasHandler(ControladoraAcessoService service) => _service = service;

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                var list = await _service.GetAllAsync();
                var data = list.Select(c => new
                {
                    id               = c.Id,
                    descricao        = c.Descricao,
                    ipAddress        = c.Ip,
                    udpPort          = c.PortaUdp,
                    tcp1Port         = c.PortaTcp1,
                    tcp2Port         = c.PortaTcp2,
                    tipoLeitora      = c.Leitora,
                    tipoAcesso       = c.TipoAcesso,
                    relayAcesso      = c.RelayAcesso,
                    relayRetroAcesso = c.RelayRetroAcesso,
                    tempoRelay       = c.TempoRelaySegundos,
                }).ToList();

                return IPCResponse.CreateSuccess(data, message.RequestId);
            }
            catch (Exception ex)
            {
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }
    }
}
