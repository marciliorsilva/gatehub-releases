using System.Text;

namespace comandasXml.Services.AccessControl.Lab
{
    /// <summary>
    /// Buffer de tracing em memória para o Lab Mode.
    ///
    /// DESIGN:
    ///   - Thread-safe via lock(_sync) leve — operações de Queue são O(1)
    ///   - Buffer FIFO de tamanho fixo: descarta eventos mais antigos quando cheio
    ///   - Zero overhead quando Lab Mode desativado (IsEnabled = false → early return)
    ///   - Singleton criado no IPCManager e injetado em TurnstileService/SecDeviceClient
    ///
    /// NÍVEIS DE EVENTO:
    ///   - Packet (SecDeviceClient): UDP/TCP, Send/Receive, bytes brutos
    ///   - Operation (TurnstileService): início/resultado de operações de alto nível
    /// </summary>
    public class TurnstileTraceService
    {
        private readonly TurnstileLabOptions _options;
        private readonly Queue<TurnstileTraceEvent> _events = new();
        private readonly object _sync = new();
        private long _eventCounter = 0;

        public bool IsEnabled => _options.Enabled;
        public int MaxEvents => _options.MaxEvents;

        public TurnstileTraceService(TurnstileLabOptions? options = null)
        {
            _options = options ?? new TurnstileLabOptions();
        }

        // -----------------------------------------------------------------------
        // Controle de ativação
        // -----------------------------------------------------------------------

        public void Enable()
        {
            _options.Enabled = true;
            Console.WriteLine("[TurnstileTraceService] Lab Mode ATIVADO — captura de pacotes iniciada.");
        }

        public void Disable()
        {
            _options.Enabled = false;
            Console.WriteLine("[TurnstileTraceService] Lab Mode DESATIVADO.");
        }

        // -----------------------------------------------------------------------
        // Gravação de eventos
        // -----------------------------------------------------------------------

        /// <summary>
        /// Registra um evento de trace.
        /// No-op quando IsEnabled = false, a menos que force=true (usado pela sessão de servidor).
        /// </summary>
        public void Record(
            TraceDirection direction,
            TraceProtocol protocol,
            byte[]? payload,
            string operation,
            bool success = true,
            string? errorMessage = null,
            double? durationMs = null,
            string endpoint = "",
            bool force = false)
        {
            if (!IsEnabled && !force) return;

            var safe = payload ?? Array.Empty<byte>();
            var id = Interlocked.Increment(ref _eventCounter);

            var evt = new TurnstileTraceEvent
            {
                Id = id,
                Timestamp = DateTime.UtcNow,
                Direction = direction,
                Protocol = protocol,
                PayloadRaw = safe,
                PayloadHex = safe.Length > 0
                    ? BitConverter.ToString(safe).Replace("-", " ")
                    : string.Empty,
                PayloadText = safe.Length > 0 ? ToSafeAscii(safe) : string.Empty,
                PayloadSize = safe.Length,
                Operation = operation,
                Success = success,
                ErrorMessage = errorMessage,
                DurationMs = durationMs,
                Endpoint = endpoint
            };

            lock (_sync)
            {
                _events.Enqueue(evt);
                while (_events.Count > _options.MaxEvents)
                    _events.Dequeue();
            }

            // Console log com prefixo padronizado para fácil grep
            var dirLabel = direction switch
            {
                TraceDirection.Send    => "SEND",
                TraceDirection.Receive => "RECV",
                _                      => "INFO"
            };
            var preview = evt.PayloadHex.Length > 60
                ? evt.PayloadHex[..60] + "..."
                : evt.PayloadHex;
            var errSuffix = success ? string.Empty : $" [ERRO: {errorMessage}]";
            Console.WriteLine($"[LAB/{protocol} {dirLabel}] {operation}: {preview}{errSuffix}");
        }

        // -----------------------------------------------------------------------
        // Leitura do buffer
        // -----------------------------------------------------------------------

        /// <summary>
        /// Retorna snapshot imutável dos eventos armazenados (mais antigo → mais novo).
        /// </summary>
        public IReadOnlyList<TurnstileTraceEvent> GetEvents()
        {
            lock (_sync)
                return _events.ToList();
        }

        /// <summary>
        /// Retorna snapshot filtrado por protocolo e/ou direção.
        /// </summary>
        public IReadOnlyList<TurnstileTraceEvent> GetEvents(
            TraceProtocol? filterProtocol,
            TraceDirection? filterDirection,
            int? limit = null)
        {
            lock (_sync)
            {
                IEnumerable<TurnstileTraceEvent> result = _events;

                if (filterProtocol.HasValue)
                    result = result.Where(e => e.Protocol == filterProtocol.Value);

                if (filterDirection.HasValue)
                    result = result.Where(e => e.Direction == filterDirection.Value);

                if (limit.HasValue && limit.Value > 0)
                    result = result.TakeLast(limit.Value);

                return result.ToList();
            }
        }

        /// <summary>
        /// Persiste o status de acesso determinado pelo negócio no evento correspondente.
        /// Thread-safe; no-op se o evento não for encontrado (já foi descartado do buffer).
        /// </summary>
        public void SetAccessStatus(long eventId, string status)
        {
            lock (_sync)
            {
                foreach (var evt in _events)
                {
                    if (evt.Id == eventId)
                    {
                        evt.AccessStatus = status;
                        return;
                    }
                }
            }
        }

        /// <summary>Limpa o buffer de eventos.</summary>
        public void Clear()
        {
            lock (_sync)
                _events.Clear();
            Console.WriteLine("[TurnstileTraceService] Buffer de eventos limpo.");
        }

        /// <summary>Número atual de eventos no buffer.</summary>
        public int Count
        {
            get { lock (_sync) return _events.Count; }
        }

        // -----------------------------------------------------------------------
        // Helpers
        // -----------------------------------------------------------------------

        private static string ToSafeAscii(byte[] data)
        {
            var sb = new StringBuilder(data.Length);
            foreach (var b in data)
                sb.Append(b >= 32 && b < 127 ? (char)b : '.');
            return sb.ToString();
        }
    }
}
