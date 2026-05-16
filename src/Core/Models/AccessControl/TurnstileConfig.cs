namespace comandasXml.Models.AccessControl
{
    /// <summary>
    /// Configuração de uma controladora/catraca SEC.
    /// Armazena os parâmetros necessários para estabelecer comunicação com o dispositivo.
    /// </summary>
    public class TurnstileConfig
    {
        /// <summary>Identificador único da controladora</summary>
        public int Id { get; set; }

        /// <summary>Nome amigável para identificação na interface</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Descrição opcional</summary>
        public string? Description { get; set; }

        /// <summary>Endereço IP da controladora na rede local</summary>
        public string IpAddress { get; set; } = string.Empty;

        /// <summary>
        /// Porta UDP para todos os comandos da placa SEC (padrão: 2000).
        /// No protocolo SEC, UDP e TCP1 usam a mesma porta por padrão.
        /// Referência Python: DEFAULT_UDP_PORT = 2000
        /// </summary>
        public int UdpPort { get; set; } = 2000;

        /// <summary>
        /// Porta TCP1 para canal de comandos/monitoramento (padrão: 2000).
        /// Referência Python: DEFAULT_TCP1_PORT = 2000
        /// </summary>
        public int Tcp1Port { get; set; } = 2000;

        /// <summary>
        /// Porta TCP2 para canal de monitoramento secundário (padrão: 2001).
        /// Referência Python: DEFAULT_TCP2_PORT = 2001
        /// </summary>
        public int Tcp2Port { get; set; } = 2001;

        /// <summary>
        /// Endereço lógico do dispositivo — não usado no protocolo 55 AA atual.
        /// Mantido para compatibilidade futura.
        /// </summary>
        public byte DeviceAddress { get; set; } = 0x01;

        /// <summary>Timeout para operações UDP em milissegundos</summary>
        public int UdpTimeoutMs { get; set; } = 3000;

        /// <summary>Timeout para operações TCP em milissegundos</summary>
        public int TcpTimeoutMs { get; set; } = 5000;

        /// <summary>Intervalo de keep-alive em milissegundos (0 = desabilitado)</summary>
        public int KeepAliveIntervalMs { get; set; } = 10000;

        /// <summary>Indica se esta controladora está ativa no sistema</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Data de criação do registro</summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>Data da última atualização</summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Retorna uma representação legível do endereço de comunicação UDP
        /// </summary>
        public string GetUdpEndpoint() => $"{IpAddress}:{UdpPort}";

        /// <summary>
        /// Retorna uma representação legível do endereço TCP1
        /// </summary>
        public string GetTcp1Endpoint() => $"{IpAddress}:{Tcp1Port}";

        /// <summary>
        /// Retorna uma representação legível do endereço TCP2
        /// </summary>
        public string GetTcp2Endpoint() => $"{IpAddress}:{Tcp2Port}";

        /// <summary>
        /// Valida se a configuração está minimamente preenchida para tentativa de conexão
        /// </summary>
        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(IpAddress)
                && UdpPort > 0 && UdpPort <= 65535
                && Tcp1Port > 0 && Tcp1Port <= 65535
                && Tcp2Port > 0 && Tcp2Port <= 65535;
        }
    }
}
