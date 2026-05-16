using System.Text.Json;
using comandasXml.IPC;
using comandasXml.Models.AccessControl;

namespace comandasXml.IPC.Handlers.AccessControl
{
    /// <summary>
    /// Handler IPC: salva ou atualiza a configuração de uma controladora.
    /// Ação: "ac-save-config"
    ///
    /// Nesta versão, a configuração é persistida em arquivo JSON local.
    /// Futuramente pode ser migrada para banco de dados quando houver
    /// integração com o sistema de comandas.
    ///
    /// Payload esperado:
    /// {
    ///   "id": 1,              // 0 ou omitido = nova controladora
    ///   "name": "Entrada Principal",
    ///   "description": "Catraca da entrada",
    ///   "ipAddress": "192.168.1.100",
    ///   "udpPort": 4370,
    ///   "tcp1Port": 4000,
    ///   "tcp2Port": 4001,
    ///   "deviceAddress": 1,
    ///   "udpTimeoutMs": 3000,
    ///   "tcpTimeoutMs": 5000,
    ///   "keepAliveIntervalMs": 10000,
    ///   "enabled": true
    /// }
    /// </summary>
    public class SaveTurnstileConfigHandler : IIPCHandler
    {
        private readonly TurnstileConfigStore _configStore;

        public string ActionName => "ac-save-config";

        public SaveTurnstileConfigHandler(TurnstileConfigStore configStore)
        {
            _configStore = configStore;
        }

        public async Task<IPCResponse> HandleAsync(IPCMessage message)
        {
            try
            {
                Console.WriteLine("[SaveTurnstileConfigHandler] Salvando configuração...");

                var data = (JsonElement)message.Data!;
                var config = ParseConfig(data);

                if (!config.IsValid())
                    return IPCResponse.CreateError(
                        "Configuração inválida: IP vazio ou porta fora do range (1–65535).",
                        message.RequestId);

                var saved = await _configStore.SaveAsync(config);

                Console.WriteLine($"[SaveTurnstileConfigHandler] ✓ Config salva — ID={saved.Id}, Name={saved.Name}");

                return IPCResponse.CreateSuccess(new { config = saved }, message.RequestId);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SaveTurnstileConfigHandler] ✗ Erro: {ex.Message}");
                return IPCResponse.CreateError(ex.Message, message.RequestId);
            }
        }

        private static TurnstileConfig ParseConfig(JsonElement data) => new()
        {
            Id = data.TryGetProperty("id", out var id) ? id.GetInt32() : 0,
            Name = data.TryGetProperty("name", out var name) ? name.GetString() ?? string.Empty : string.Empty,
            Description = data.TryGetProperty("description", out var desc) ? desc.GetString() : null,
            IpAddress = data.TryGetProperty("ipAddress", out var ip) ? ip.GetString() ?? string.Empty : string.Empty, // FIX C8
            UdpPort = data.TryGetProperty("udpPort", out var udp) ? udp.GetInt32() : 4370,
            Tcp1Port = data.TryGetProperty("tcp1Port", out var tcp1) ? tcp1.GetInt32() : 4000,
            Tcp2Port = data.TryGetProperty("tcp2Port", out var tcp2) ? tcp2.GetInt32() : 4001,
            DeviceAddress = data.TryGetProperty("deviceAddress", out var addr) ? (byte)addr.GetInt32() : (byte)0x01,
            UdpTimeoutMs = data.TryGetProperty("udpTimeoutMs", out var udpTo) ? udpTo.GetInt32() : 3000,
            TcpTimeoutMs = data.TryGetProperty("tcpTimeoutMs", out var tcpTo) ? tcpTo.GetInt32() : 5000,
            KeepAliveIntervalMs = data.TryGetProperty("keepAliveIntervalMs", out var ka) ? ka.GetInt32() : 10000,
            Enabled = !data.TryGetProperty("enabled", out var en) || en.GetBoolean()
        };
    }
}
