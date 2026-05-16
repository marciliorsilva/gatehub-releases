using comandasXml.Models.AccessControl;

namespace comandasXml.Services.AccessControl
{
    /// <summary>
    /// Service de diagnóstico da controladora SEC.
    /// Permite comparar estados antes/depois de operações, gerar relatórios
    /// técnicos e expor informações úteis para suporte e troubleshooting.
    ///
    /// Segue o padrão inspirado no código Python de bancada: captura snapshots
    /// de status e compara para verificar se os comandos produziram efeito.
    /// </summary>
    public class TurnstileDiagnosticsService
    {
        private readonly TurnstileService _turnstileService;

        public TurnstileDiagnosticsService(TurnstileService turnstileService)
        {
            _turnstileService = turnstileService;
        }

        // -----------------------------------------------------------------------
        // Diagnóstico completo
        // -----------------------------------------------------------------------

        /// <summary>
        /// Executa um diagnóstico completo da controladora:
        ///   1. Testa conexão UDP
        ///   2. Lê status atual
        ///   3. Reporta alcançabilidade TCP (tenta conectar e desconecta)
        ///   4. Retorna relatório consolidado
        /// </summary>
        public async Task<DiagnosticsReport> RunFullDiagnosticsAsync(
            TurnstileConfig config,
            CancellationToken cancellationToken = default)
        {
            Console.WriteLine($"[TurnstileDiagnosticsService] Iniciando diagnóstico completo para {config.GetUdpEndpoint()}...");

            var report = new DiagnosticsReport
            {
                Config = config,
                StartedAt = DateTime.UtcNow
            };

            // --- Teste UDP ---
            try
            {
                var connResult = await _turnstileService.TestConnectionAsync(config, cancellationToken);
                report.UdpReachable = connResult.UdpReachable;
                report.UdpLatencyMs = connResult.UdpLatencyMs;
                report.StatusSnapshot = connResult.StatusSnapshot;
                report.ConnectionTestMessage = connResult.Message;
            }
            catch (Exception ex)
            {
                report.UdpReachable = false;
                report.ConnectionTestMessage = $"Erro durante teste UDP: {ex.Message}";
                Console.WriteLine($"[TurnstileDiagnosticsService] ✗ Erro UDP: {ex.Message}");
            }

            // --- Teste TCP1 ---
            report.Tcp1Reachable = await TestTcpPortAsync(config.IpAddress, config.Tcp1Port, config.TcpTimeoutMs, cancellationToken);

            // --- Teste TCP2 ---
            report.Tcp2Reachable = await TestTcpPortAsync(config.IpAddress, config.Tcp2Port, config.TcpTimeoutMs, cancellationToken);

            report.FinishedAt = DateTime.UtcNow;
            report.DurationMs = (report.FinishedAt - report.StartedAt).TotalMilliseconds;

            Console.WriteLine($"[TurnstileDiagnosticsService] Diagnóstico concluído em {report.DurationMs:F0}ms — " +
                              $"UDP={report.UdpReachable} TCP1={report.Tcp1Reachable} TCP2={report.Tcp2Reachable}");

            return report;
        }

        // -----------------------------------------------------------------------
        // Comparação de status
        // -----------------------------------------------------------------------

        /// <summary>
        /// Captura dois snapshots de status (antes e depois) com um intervalo entre eles.
        /// Retorna as diferenças encontradas.
        /// Útil para verificar se um comando TCP produziu efeito visível no status UDP.
        /// </summary>
        public async Task<StatusComparisonResult> CompareStatusBeforeAndAfterAsync(
            TurnstileConfig config,
            int delayBetweenMs = 500,
            CancellationToken cancellationToken = default)
        {
            Console.WriteLine("[TurnstileDiagnosticsService] Capturando status ANTES...");
            var before = await _turnstileService.GetStatusAsync(config, cancellationToken);

            // FIX M4: leitura falhou — comparação seria inútil e enganosa
            if (!before.IsValid)
            {
                Console.WriteLine($"[TurnstileDiagnosticsService] ✗ Status ANTES inválido: {before.ErrorMessage}");
                return new StatusComparisonResult
                {
                    Before = before,
                    After = before,
                    Changes = new Dictionary<string, (object? Before, object? After)>(),
                    CapturedAt = DateTime.UtcNow
                };
            }

            await Task.Delay(delayBetweenMs, cancellationToken);

            Console.WriteLine("[TurnstileDiagnosticsService] Capturando status DEPOIS...");
            var after = await _turnstileService.GetStatusAsync(config, cancellationToken);

            var changes = SecStatusParser.CompareStatus(before, after);

            Console.WriteLine($"[TurnstileDiagnosticsService] Comparação: {changes.Count} mudanças detectadas");
            foreach (var kvp in changes)
                Console.WriteLine($"  {kvp.Key}: {kvp.Value.Before} → {kvp.Value.After}");

            return new StatusComparisonResult
            {
                Before = before,
                After = after,
                Changes = changes,
                CapturedAt = DateTime.UtcNow
            };
        }

        // -----------------------------------------------------------------------
        // Helpers
        // -----------------------------------------------------------------------

        private static async Task<bool> TestTcpPortAsync(
            string ip,
            int port,
            int timeoutMs,
            CancellationToken cancellationToken)
        {
            try
            {
                using var tcp = new System.Net.Sockets.TcpClient();
                await tcp.ConnectAsync(ip, port, cancellationToken)
                    .AsTask()
                    .WaitAsync(TimeSpan.FromMilliseconds(timeoutMs), cancellationToken);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    // -----------------------------------------------------------------------
    // DTOs de diagnóstico
    // -----------------------------------------------------------------------

    /// <summary>
    /// Relatório completo de diagnóstico da controladora.
    /// </summary>
    public class DiagnosticsReport
    {
        public TurnstileConfig Config { get; set; } = null!;
        public bool UdpReachable { get; set; }
        public double? UdpLatencyMs { get; set; }
        public bool Tcp1Reachable { get; set; }
        public bool Tcp2Reachable { get; set; }
        public TurnstileStatus? StatusSnapshot { get; set; }
        public string ConnectionTestMessage { get; set; } = string.Empty;
        public DateTime StartedAt { get; set; }
        public DateTime FinishedAt { get; set; }
        public double DurationMs { get; set; }

        /// <summary>Retorna true se UDP e pelo menos TCP1 forem alcançáveis</summary>
        public bool IsFullyOperational => UdpReachable && Tcp1Reachable;

        public string GetSummary()
        {
            var udp = UdpReachable ? $"OK ({UdpLatencyMs:F1}ms)" : "FALHOU";
            var tcp1 = Tcp1Reachable ? "OK" : "FALHOU";
            var tcp2 = Tcp2Reachable ? "OK" : "FALHOU";
            return $"UDP={udp} | TCP1={tcp1} | TCP2={tcp2} | {DurationMs:F0}ms total";
        }
    }

    /// <summary>
    /// Resultado da comparação de dois snapshots de status.
    /// </summary>
    public class StatusComparisonResult
    {
        public TurnstileStatus Before { get; set; } = null!;
        public TurnstileStatus After { get; set; } = null!;
        public Dictionary<string, (object? Before, object? After)> Changes { get; set; } = new();
        public DateTime CapturedAt { get; set; }
        public bool HasChanges => Changes.Count > 0;
    }
}
