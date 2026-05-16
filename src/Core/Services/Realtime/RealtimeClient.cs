using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using comandasXml.Models.Realtime;

namespace comandasXml.Services.Realtime
{
    public class RealtimeClient : IDisposable
    {
        private ClientWebSocket? _ws;
        private CancellationTokenSource? _cts;
        private bool _connected;

        public bool IsConnected => _connected && _ws?.State == WebSocketState.Open;
        public event Action<RealtimeMessage>? MessageReceived;

        /// <summary>Fired when the connection is lost unexpectedly (not via DisconnectAsync).</summary>
        public event Action? Disconnected;

        public async Task<bool> ConnectAsync(string host, int port)
        {
            // Clean up previous attempt before creating new socket/token
            _cts?.Cancel();
            _cts?.Dispose();
            if (_ws != null)
            {
                try { _ws.Abort(); } catch { }
                _ws.Dispose();
                _ws = null;
            }

            _cts = new CancellationTokenSource();
            try
            {
                _ws = new ClientWebSocket();
                await _ws.ConnectAsync(new Uri($"ws://{host}:{port}/realtime/"), _cts.Token);
                _connected = true;
                Console.WriteLine($"[RealtimeClient] Connected to {host}:{port}");
                _ = ReceiveLoopAsync(_cts.Token);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[RealtimeClient] Connect failed: {ex.Message}");
                _connected = false;
                return false;
            }
        }

        public async Task SendAsync(RealtimeMessage msg)
        {
            if (!IsConnected || _ws == null) return;
            try
            {
                var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
                byte[] data = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(msg, options));
                await _ws.SendAsync(new ArraySegment<byte>(data), WebSocketMessageType.Text, true, CancellationToken.None);
            }
            catch (Exception ex) { Console.WriteLine($"[RealtimeClient] Send error: {ex.Message}"); }
        }

        public async Task DisconnectAsync()
        {
            _connected = false;
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
            try
            {
                if (_ws?.State == WebSocketState.Open)
                    await _ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "disconnect", CancellationToken.None);
            }
            catch { }
            _ws?.Dispose();
            _ws = null;
        }

        private async Task ReceiveLoopAsync(CancellationToken ct)
        {
            var buffer = new byte[16 * 1024];
            bool unexpected = false;
            while (!ct.IsCancellationRequested && _ws?.State == WebSocketState.Open)
            {
                try
                {
                    using var ms = new System.IO.MemoryStream();
                    WebSocketReceiveResult result;
                    do
                    {
                        result = await _ws.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
                        if (result.MessageType == WebSocketMessageType.Close) { unexpected = true; break; }
                        ms.Write(buffer, 0, result.Count);
                    } while (!result.EndOfMessage);

                    if (result.MessageType == WebSocketMessageType.Close) { break; }
                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        var json = Encoding.UTF8.GetString(ms.ToArray());
                        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                        var msg = JsonSerializer.Deserialize<RealtimeMessage>(json, options);
                        if (msg != null) MessageReceived?.Invoke(msg);
                    }
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex)
                {
                    Console.WriteLine($"[RealtimeClient] Receive error: {ex.Message}");
                    unexpected = true;
                    break;
                }
            }
            _connected = false;
            if (unexpected && !ct.IsCancellationRequested)
                Disconnected?.Invoke();
        }

        public void Dispose() => DisconnectAsync().GetAwaiter().GetResult();
    }
}
