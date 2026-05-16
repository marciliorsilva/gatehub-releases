namespace comandasXml.Services.AccessControl.Lab
{
    /// <summary>Direção do pacote/evento no trace.</summary>
    public enum TraceDirection
    {
        /// <summary>Dado enviado para a placa</summary>
        Send,
        /// <summary>Dado recebido da placa</summary>
        Receive,
        /// <summary>Evento interno de operação (início/fim/erro)</summary>
        Internal
    }

    /// <summary>Protocolo de rede do evento.</summary>
    public enum TraceProtocol
    {
        UDP,
        TCP1,
        TCP2,
        /// <summary>Sem protocolo de rede — evento interno de operação</summary>
        None
    }

    /// <summary>
    /// Representa um evento de trace capturado pelo Lab Mode.
    ///
    /// Cada instância é imutável após criação (init-only properties).
    /// Criada por TurnstileTraceService.Record() — nunca instanciar diretamente.
    /// </summary>
    public class TurnstileTraceEvent
    {
        /// <summary>ID sequencial monotônico (Interlocked.Increment)</summary>
        public long Id { get; init; }

        /// <summary>Timestamp UTC da captura</summary>
        public DateTime Timestamp { get; init; } = DateTime.UtcNow;

        /// <summary>Direção do fluxo: Send / Receive / Internal</summary>
        public TraceDirection Direction { get; init; }

        /// <summary>Protocolo de rede: UDP / TCP1 / TCP2 / None</summary>
        public TraceProtocol Protocol { get; init; }

        /// <summary>Bytes brutos do payload (cópia defensiva feita em Record())</summary>
        public byte[] PayloadRaw { get; init; } = Array.Empty<byte>();

        /// <summary>Payload em hexadecimal — "55 AA 03 06 02 00..."</summary>
        public string PayloadHex { get; init; } = string.Empty;

        /// <summary>
        /// Payload em texto seguro — bytes imprimíveis são mantidos, outros viram '.'
        /// Útil para ver texto ASCII em respostas TCP.
        /// </summary>
        public string PayloadText { get; init; } = string.Empty;

        /// <summary>Tamanho em bytes do payload</summary>
        public int PayloadSize { get; init; }

        /// <summary>Latência de rede em milissegundos (disponível em Receive e Internal)</summary>
        public double? DurationMs { get; init; }

        /// <summary>
        /// Nome da operação de alto nível que gerou este evento.
        /// Exemplos: "GetStatus", "RelayOn_R1", "UdpFireAndForget", "Tcp1Connect"
        /// </summary>
        public string Operation { get; init; } = string.Empty;

        /// <summary>true = operação/transmissão bem-sucedida</summary>
        public bool Success { get; init; } = true;

        /// <summary>Mensagem de erro (apenas quando Success = false)</summary>
        public string? ErrorMessage { get; init; }

        /// <summary>IP:porta do endpoint remoto (ex: "192.168.1.100:2000")</summary>
        public string Endpoint { get; init; } = string.Empty;

        /// <summary>
        /// Status de acesso determinado pelo negócio quando este evento foi processado.
        /// "LIBERADA" | "BLOQUEADA" | null (ainda não processado).
        /// Mutável para permitir preenchimento assíncrono após a captura do pacote.
        /// </summary>
        public string? AccessStatus { get; set; }
    }
}
