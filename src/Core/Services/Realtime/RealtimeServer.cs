using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using comandasXml.Models.Realtime;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace comandasXml.Services.Realtime
{
    /// <summary>
    /// Servidor WebSocket baseado em Kestrel.
    /// Kestrel faz bind TCP direto — não passa pelo HTTP.SYS do Windows,
    /// portanto não exige URL ACL (netsh) nem privilégios de administrador.
    /// </summary>
    public class RealtimeServer : IAsyncDisposable
    {
        public const int WsPort = 5055;

        private WebApplication? _app;
        private readonly ConcurrentDictionary<string, WebSocket> _clients = new();
        private readonly JsonSerializerOptions _jsonOpts =
            new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        private readonly JsonSerializerOptions _jsonReadOpts =
            new() { PropertyNameCaseInsensitive = true };

        private bool _running;

        public bool IsRunning => _running;
        public int ClientCount => _clients.Count;

        /// <summary>
        /// Fired when a connected client sends a message to the server.
        /// Parameters: (clientId, message).
        /// </summary>
        public event Action<string, RealtimeMessage>? MessageReceivedFromClient;

        public async Task StartAsync(int port = WsPort)
        {
            if (_running) return;

            var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions
            {
                ContentRootPath = AppContext.BaseDirectory
            });

            builder.WebHost
                .UseKestrelCore()
                .ConfigureKestrel(opts => opts.ListenAnyIP(port));

            builder.Logging.ClearProviders();

            _app = builder.Build();
            _app.UseWebSockets(new WebSocketOptions
            {
                KeepAliveInterval = TimeSpan.FromSeconds(30)
            });

            _app.Map("/realtime/", HandleConnectionAsync);

            await _app.StartAsync();
            _running = true;
            Console.WriteLine($"[RealtimeServer] Kestrel iniciado — escutando em 0.0.0.0:{port}/realtime/");
        }

        public async Task StopAsync()
        {
            if (!_running) return;
            _running = false;

            foreach (var (_, ws) in _clients)
                try { ws.Abort(); } catch { }
            _clients.Clear();

            try { await (_app?.StopAsync() ?? Task.CompletedTask); } catch { }
            _app = null;
            Console.WriteLine("[RealtimeServer] Parado.");
        }

        public async Task BroadcastAsync(RealtimeMessage msg)
        {
            if (!_running || _clients.IsEmpty) return;

            byte[] data = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(msg, _jsonOpts));
            await BroadcastRawAsync(data, excludeClientId: null);
        }

        private async Task BroadcastRawAsync(byte[] data, string? excludeClientId)
        {
            var segment = new ArraySegment<byte>(data);
            var dead = new List<string>();

            foreach (var (id, ws) in _clients)
            {
                if (id == excludeClientId) continue;
                if (ws.State != WebSocketState.Open) { dead.Add(id); continue; }
                try
                {
                    await ws.SendAsync(segment, WebSocketMessageType.Text, true, CancellationToken.None);
                }
                catch { dead.Add(id); }
            }

            foreach (var id in dead) _clients.TryRemove(id, out _);
        }

        private async Task HandleConnectionAsync(HttpContext ctx)
        {
            if (!ctx.WebSockets.IsWebSocketRequest)
            {
                ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            var ws = await ctx.WebSockets.AcceptWebSocketAsync();
            var id = Guid.NewGuid().ToString("N")[..8];
            _clients[id] = ws;
            Console.WriteLine($"[RealtimeServer] Cliente {id} conectado. Total: {_clients.Count}");

            var buffer = new byte[16 * 1024];
            try
            {
                while (ws.State == WebSocketState.Open)
                {
                    using var ms = new System.IO.MemoryStream();
                    WebSocketReceiveResult result;
                    do
                    {
                        result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), ctx.RequestAborted);
                        if (result.MessageType != WebSocketMessageType.Close)
                            ms.Write(buffer, 0, result.Count);
                    } while (!result.EndOfMessage && result.MessageType != WebSocketMessageType.Close);

                    if (result.MessageType == WebSocketMessageType.Close) break;

                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        var json = Encoding.UTF8.GetString(ms.ToArray());
                        try
                        {
                            var msg = JsonSerializer.Deserialize<RealtimeMessage>(json, _jsonReadOpts);
                            if (msg != null)
                            {
                                // Notify coordinator (for logging, counters, push to UI)
                                MessageReceivedFromClient?.Invoke(id, msg);
                                // Retransmit to all OTHER connected clients
                                var raw = Encoding.UTF8.GetBytes(json);
                                _ = BroadcastRawAsync(raw, excludeClientId: id);
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"[RealtimeServer] Erro ao processar mensagem de {id}: {ex.Message}");
                        }
                    }
                }
            }
            catch (OperationCanceledException) { }
            catch (WebSocketException) { }
            finally
            {
                _clients.TryRemove(id, out _);
                if (ws.State == WebSocketState.CloseReceived)
                    try { await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None); } catch { }
                try { ws.Dispose(); } catch { }
                Console.WriteLine($"[RealtimeServer] Cliente {id} desconectado. Total: {_clients.Count}");
            }
        }

        public async ValueTask DisposeAsync() => await StopAsync();
        public void Dispose() => StopAsync().GetAwaiter().GetResult();
    }
}
