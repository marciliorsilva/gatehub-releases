using System.Net;
using System.Net.Sockets;
using System.Text;

namespace comandasXml.Services.Realtime
{
    public class RealtimeDiscoveryService : IDisposable
    {
        public const int UdpPort = 5056;
        private const string DiscoverMsg = "MH_ACESSO_REALTIME_DISCOVER";
        private const string HerePrefix = "MH_ACESSO_REALTIME_HERE:";

        private UdpClient? _udpServer;
        private CancellationTokenSource? _cts;
        private bool _running;

        /// <summary>
        /// Broadcasts a discovery request and waits up to <paramref name="timeout"/> for a server response.
        /// Returns (ip, port) if a server was found, null otherwise.
        /// </summary>
        public async Task<(string ip, int port)?> DiscoverServerAsync(int wsPort, TimeSpan timeout)
        {
            using var udp = new UdpClient();
            udp.EnableBroadcast = true;

            byte[] discover = Encoding.UTF8.GetBytes(DiscoverMsg);
            var broadcastEndpoint = new IPEndPoint(IPAddress.Broadcast, UdpPort);

            try
            {
                await udp.SendAsync(discover, discover.Length, broadcastEndpoint);
                Console.WriteLine("[RealtimeDiscovery] Discovery broadcast sent");

                using var cts = new CancellationTokenSource(timeout);
                while (!cts.Token.IsCancellationRequested)
                {
                    try
                    {
                        var result = await udp.ReceiveAsync(cts.Token);
                        var msg = Encoding.UTF8.GetString(result.Buffer);
                        if (msg.StartsWith(HerePrefix))
                        {
                            var parts = msg[HerePrefix.Length..].Split(':');
                            if (parts.Length == 2 && int.TryParse(parts[1], out var port))
                            {
                                Console.WriteLine($"[RealtimeDiscovery] Server found at {parts[0]}:{port}");
                                return (parts[0], port);
                            }
                        }
                    }
                    catch (OperationCanceledException) { break; }
                    catch (SocketException) { break; }
                }
            }
            catch (Exception ex) { Console.WriteLine($"[RealtimeDiscovery] Discovery error: {ex.Message}"); }

            Console.WriteLine("[RealtimeDiscovery] No server found.");
            return null;
        }

        /// <summary>
        /// Starts listening for discovery requests and responding with this machine's server address.
        /// </summary>
        public void StartResponder(int wsPort)
        {
            if (_running) return;
            _cts = new CancellationTokenSource();
            _running = true;
            _ = ResponderLoopAsync(wsPort, _cts.Token);
        }

        public void StopResponder()
        {
            _running = false;
            _cts?.Cancel();
            try { _udpServer?.Close(); } catch { }
        }

        private async Task ResponderLoopAsync(int wsPort, CancellationToken ct)
        {
            try
            {
                _udpServer = new UdpClient(UdpPort);
                Console.WriteLine($"[RealtimeDiscovery] Responder listening on UDP {UdpPort}");

                while (!ct.IsCancellationRequested)
                {
                    try
                    {
                        var result = await _udpServer.ReceiveAsync(ct);
                        var msg = Encoding.UTF8.GetString(result.Buffer);
                        if (msg == DiscoverMsg)
                        {
                            var localIp = GetLocalIpAddress();
                            var response = Encoding.UTF8.GetBytes($"{HerePrefix}{localIp}:{wsPort}");
                            await _udpServer.SendAsync(response, response.Length, result.RemoteEndPoint);
                            Console.WriteLine($"[RealtimeDiscovery] Responded to discovery from {result.RemoteEndPoint}");
                        }
                    }
                    catch (OperationCanceledException) { break; }
                    catch (Exception ex)
                    {
                        if (!ct.IsCancellationRequested)
                            Console.WriteLine($"[RealtimeDiscovery] Responder error: {ex.Message}");
                    }
                }
            }
            catch (Exception ex) { Console.WriteLine($"[RealtimeDiscovery] Responder start error: {ex.Message}"); }
        }

        public static string GetLocalIpAddress()
        {
            try
            {
                using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                socket.Connect("8.8.8.8", 80);
                return ((IPEndPoint)socket.LocalEndPoint!).Address.ToString();
            }
            catch { return "127.0.0.1"; }
        }

        public void Dispose() => StopResponder();
    }
}
