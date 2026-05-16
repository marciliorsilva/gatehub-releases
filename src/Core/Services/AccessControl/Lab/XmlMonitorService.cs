using System.Diagnostics;
using System.Text.RegularExpressions;

namespace comandasXml.Services.AccessControl.Lab
{
    /// <summary>
    /// Monitora uma pasta em busca de novos arquivos XML DATAPACKET gerados pelo sistema de caixa.
    ///
    /// Estratégia híbrida (resiliente a caminhos de rede UNC):
    ///   1. FileSystemWatcher — notificação imediata para pastas locais
    ///   2. Timer periódico (30s) — fallback para caminhos de rede onde o watcher pode falhar
    ///
    /// Processamento de cada arquivo:
    ///   - Leitura com até 3 tentativas (500ms entre tentativas) — arquivo pode estar sendo escrito
    ///   - Parse via XmlEventParser
    ///   - Sucesso: arquivo excluído; falha: arquivo mantido + evento de erro registrado
    ///
    /// Eventos processados são mantidos em buffer circular em memória (máx. MaxEvents).
    /// Thread-safe para GetEvents() / Clear() chamados a partir de qualquer thread.
    /// </summary>
    public class XmlMonitorService : IDisposable
    {
        // ── Configuração ──────────────────────────────────────────────────────────

        private const int MaxEvents          = 500;
        private const int RetryCount         = 3;
        private const int RetryDelayMs       = 500;
        private const int PeriodicIntervalMs = 30_000;
        private const int MaxParallelFiles   = 4;

        // ── Estado ────────────────────────────────────────────────────────────────

        private readonly string _folderPath;

        private readonly List<XmlServerEvent>    _events = new();
        private readonly object                  _eventsLock = new();
        private int                              _nextId = 1;

        private FileSystemWatcher? _watcher;
        private System.Threading.Timer? _periodicTimer;

        // Controle de arquivos em processamento concorrente (evita duas threads no mesmo arquivo)
        private readonly HashSet<string>  _processing = new(StringComparer.OrdinalIgnoreCase);
        private readonly object           _processingLock = new();

        // Arquivos já parseados com sucesso mas cujo delete falhou (rede/permissão).
        // Persistem entre ciclos de scan para não serem reprocessados indefinidamente.
        private readonly HashSet<string>  _processedPendingDelete = new(StringComparer.OrdinalIgnoreCase);
        private readonly object           _pendingDeleteLock = new();

        /// <summary>
        /// Callback invocado pelo backend para cada evento externo bem-sucedido.
        /// Permite atualizar o banco sem depender do frontend.
        /// </summary>
        public Func<XmlParseResult, Task>? BackendProcessor { get; set; }

        private bool _disposed = false;

        // Extrai MachineName e PID de nomes no formato: *.xml.MACHINE.PID[.GUID].tmp
        private static readonly Regex _tmpOwnerPattern =
            new(@"\.xml\.([^.]+)\.(\d+)(?:\.[0-9a-fA-F]+)?\.tmp$",
                RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // ── Construtor ────────────────────────────────────────────────────────────

        public XmlMonitorService(string folderPath)
        {
            _folderPath = folderPath;
        }

        // ── Ciclo de vida ─────────────────────────────────────────────────────────

        /// <summary>
        /// Inicia o monitoramento. Faz um scan inicial da pasta e configura
        /// FileSystemWatcher + timer periódico.
        /// </summary>
        public void Start()
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(XmlMonitorService));

            Console.WriteLine($"[XmlMonitorService] Iniciando monitoramento em: {_folderPath}");

            // Scan inicial para pegar arquivos já presentes
            _ = Task.Run(() => ScanFolderAsync());

            // FileSystemWatcher
            try
            {
                _watcher = new FileSystemWatcher(_folderPath, "*.xml")
                {
                    NotifyFilter          = NotifyFilters.FileName | NotifyFilters.LastWrite,
                    IncludeSubdirectories = false,
                    EnableRaisingEvents   = true,
                };
                _watcher.Created += OnFileCreated;
                _watcher.Changed += OnFileCreated; // alguns sistemas geram Changed em vez de Created
                Console.WriteLine("[XmlMonitorService] FileSystemWatcher ativo.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[XmlMonitorService] FileSystemWatcher indisponível ({ex.Message}). Usando apenas timer periódico.");
                _watcher = null;
            }

            // Timer periódico (fallback e redundância)
            _periodicTimer = new System.Threading.Timer(
                _ => _ = Task.Run(() => ScanFolderAsync()),
                null,
                PeriodicIntervalMs,
                PeriodicIntervalMs);
        }

        /// <summary>Para o monitoramento e libera recursos.</summary>
        public void Stop()
        {
            Dispose();
        }

        // ── Acesso aos eventos ────────────────────────────────────────────────────

        /// <summary>Retorna cópia thread-safe da lista de eventos (mais recentes primeiro).</summary>
        public IReadOnlyList<XmlServerEvent> GetEvents()
        {
            lock (_eventsLock)
                return _events.AsReadOnly();
        }

        /// <summary>Remove todos os eventos da memória.</summary>
        public void Clear()
        {
            lock (_eventsLock)
                _events.Clear();
        }

        // ── Handlers do FileSystemWatcher ─────────────────────────────────────────

        private void OnFileCreated(object sender, FileSystemEventArgs e)
        {
            // Delay de 200 ms antes da primeira leitura: o caixa ainda pode estar gravando o arquivo.
            _ = Task.Run(() => ProcessFileAsync(e.FullPath, initialDelayMs: 200));
        }

        // ── Scan periódico / inicial ──────────────────────────────────────────────

        private async Task ScanFolderAsync()
        {
            try
            {
                if (!Directory.Exists(_folderPath))
                {
                    Console.WriteLine($"[XmlMonitorService] Pasta não encontrada: {_folderPath}");
                    return;
                }

                // Remover .tmp órfãos desta máquina cujo processo já encerrou.
                // Não usa timestamp — clock skew em caminhos UNC tornaria isso não confiável.
                // Não toca em .tmp de outras máquinas (elas fazem sua própria limpeza).
                string myMachine = Environment.MachineName;
                foreach (var staleTmp in Directory.GetFiles(_folderPath, "*.tmp", SearchOption.TopDirectoryOnly))
                {
                    var m = _tmpOwnerPattern.Match(Path.GetFileName(staleTmp));
                    if (!m.Success) continue;
                    if (!m.Groups[1].Value.Equals(myMachine, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!int.TryParse(m.Groups[2].Value, out int pid)) continue;

                    bool alive;
                    try { using var p = Process.GetProcessById(pid); alive = true; }
                    catch (ArgumentException) { alive = false; }

                    if (!alive)
                        try { File.Delete(staleTmp); } catch { }
                }

                var files = Directory.GetFiles(_folderPath, "*.xml", SearchOption.TopDirectoryOnly);

                // Limpar entradas de arquivos que foram removidos externamente (ex: operador apagou manualmente)
                lock (_pendingDeleteLock)
                    _processedPendingDelete.RemoveWhere(f => !File.Exists(f));

                using var semaphore = new SemaphoreSlim(MaxParallelFiles);
                var tasks = files
                    .Where(f => { lock (_pendingDeleteLock) return !_processedPendingDelete.Contains(f); })
                    .Select(async file =>
                    {
                        await semaphore.WaitAsync();
                        try { await ProcessFileAsync(file); }
                        finally { semaphore.Release(); }
                    });
                await Task.WhenAll(tasks);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[XmlMonitorService] Erro no scan: {ex.Message}");
            }
        }

        // ── Processamento de um arquivo ───────────────────────────────────────────

        private async Task ProcessFileAsync(string filePath, int initialDelayMs = 0)
        {
            // Evita processamento concorrente do mesmo arquivo
            lock (_processingLock)
            {
                if (_processing.Contains(filePath))
                    return;
                _processing.Add(filePath);
            }

            try
            {
                if (initialDelayMs > 0)
                    await Task.Delay(initialDelayMs);

                // Até RetryCount tentativas com RetryDelayMs entre elas.
                // IOException (arquivo em uso) é relançada por ParseFile e capturada aqui.
                XmlParseResult? result = null;
                for (int attempt = 1; attempt <= RetryCount; attempt++)
                {
                    try
                    {
                        result = XmlEventParser.ParseFile(filePath);
                        break; // leitura OK — sai do loop
                    }
                    catch (IOException ex)
                    {
                        if (attempt < RetryCount)
                        {
                            await Task.Delay(RetryDelayMs);
                        }
                        else
                        {
                            // Esgotou tentativas — registra falha com mensagem clara
                            result = XmlParseResult.Failure(
                                filePath,
                                $"Arquivo em uso após {RetryCount} tentativas: {ex.Message}");
                        }
                    }
                }

                if (result == null)
                    result = XmlParseResult.Failure(filePath, "Arquivo ilegível após 3 tentativas.");

                var fileName = Path.GetFileName(filePath);

                // XML gerado internamente (ORIGEM="INTERNA"): excluir e registrar como ignorado,
                // sem atualizar a base — evita reprocessamento duplicado de comandas.
                if (result.Success && result.IsInternal)
                {
                    try { File.Delete(filePath); }
                    catch
                    {
                        lock (_pendingDeleteLock)
                            _processedPendingDelete.Add(filePath);
                    }
                    Console.WriteLine($"[XmlMonitorService] XML interno ignorado: {fileName} — comanda {result.ComandaId}");
                    AddEvent(new XmlServerEvent
                    {
                        Id         = NextId(),
                        Timestamp  = DateTime.UtcNow,
                        FileName   = fileName,
                        ComandaId  = result.ComandaId,
                        Evento     = result.Evento,
                        EventoText = "ignorado",
                        Message    = $"XML interno ignorado — comanda {result.ComandaId}",
                        Success    = true,
                    });
                    return;
                }

                if (result.Success)
                {
                    // Excluir arquivo após parse bem-sucedido
                    try
                    {
                        File.Delete(filePath);
                        Console.WriteLine($"[XmlMonitorService] Processado e excluído: {fileName} — comanda {result.ComandaId} ({result.EventoText})");
                    }
                    catch (Exception delEx)
                    {
                        Console.WriteLine($"[XmlMonitorService] Parse OK mas falha ao excluir {fileName}: {delEx.Message}");
                        // Marca como processado para não reprocessar nas próximas varreduras.
                        // A entrada é removida automaticamente quando o arquivo sumir da pasta.
                        lock (_pendingDeleteLock)
                            _processedPendingDelete.Add(filePath);
                    }

                    // Aciona atualização de banco diretamente no backend (sem depender de aba aberta)
                    if (BackendProcessor != null)
                    {
                        _ = Task.Run(async () =>
                        {
                            try { await BackendProcessor(result); }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"[XmlMonitorService] BackendProcessor error: {ex.Message}");
                            }
                        });
                    }

                    AddEvent(new XmlServerEvent
                    {
                        Id         = NextId(),
                        Timestamp  = DateTime.UtcNow,
                        FileName   = fileName,
                        ComandaId  = result.ComandaId,
                        Evento     = result.Evento,
                        EventoText = result.EventoText,
                        Message    = $"Comanda {result.ComandaId} {result.EventoText}",
                        Success    = true,
                    });
                }
                else
                {
                    // Manter arquivo — o operador pode corrigir manualmente
                    Console.WriteLine($"[XmlMonitorService] Falha ao processar {fileName}: {result.Error}");

                    AddEvent(new XmlServerEvent
                    {
                        Id           = NextId(),
                        Timestamp    = DateTime.UtcNow,
                        FileName     = fileName,
                        ComandaId    = string.Empty,
                        Evento       = string.Empty,
                        EventoText   = "erro",
                        Message      = $"Falha ao processar: {result.Error}",
                        Success      = false,
                        ErrorMessage = result.Error,
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[XmlMonitorService] Erro inesperado ao processar {filePath}: {ex.Message}");
            }
            finally
            {
                lock (_processingLock)
                    _processing.Remove(filePath);
            }
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        private void AddEvent(XmlServerEvent ev)
        {
            lock (_eventsLock)
            {
                _events.Insert(0, ev); // mais recente no início
                if (_events.Count > MaxEvents)
                    _events.RemoveAt(_events.Count - 1);
            }
        }

        private int NextId()
        {
            return Interlocked.Increment(ref _nextId);
        }

        // ── IDisposable ───────────────────────────────────────────────────────────

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _watcher?.Dispose();
            _watcher = null;

            _periodicTimer?.Dispose();
            _periodicTimer = null;

            Console.WriteLine("[XmlMonitorService] Encerrado.");
        }
    }
}
