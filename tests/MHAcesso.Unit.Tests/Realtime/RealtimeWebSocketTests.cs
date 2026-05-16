using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using comandasXml.Models.Realtime;
using comandasXml.Services.Realtime;

namespace MHAcesso.Unit.Tests.Realtime;

/// <summary>
/// Testes de integração para RealtimeClient e RealtimeServer.
/// Usam Kestrel real em porta efêmera — sem mock de WebSocket.
/// Cada teste cria seu próprio servidor e cliente para isolamento completo.
///
/// Cenários cobertos:
///   - Conexão / desconexão do cliente
///   - Reconexão após falha (garantia de que _ws/_cts anteriores são liberados)
///   - Envio cliente → servidor (MessageReceivedFromClient)
///   - Broadcast servidor → cliente (MessageReceived)
///   - Evento Disconnected quando servidor cai inesperadamente
///   - Frames WebSocket fragmentados recebidos pelo servidor (novo reassembly loop)
///   - Frames WebSocket fragmentados recebidos pelo cliente via retransmissão
///   - ClientCount atualizado em connect/disconnect
/// </summary>
public class RealtimeWebSocketTests : IAsyncLifetime
{
    private RealtimeServer _server = null!;
    private int _port;

    public async Task InitializeAsync()
    {
        _server = new RealtimeServer();
        _port = FindFreePort();
        await _server.StartAsync(_port);
    }

    public async Task DisposeAsync()
    {
        try { await _server.StopAsync(); } catch { }
    }

    private Uri ServerUri => new($"ws://localhost:{_port}/realtime/");

    private static int FindFreePort()
    {
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        int port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static JsonSerializerOptions CamelCaseOptions =>
        new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    // ── RealtimeClient: conexão ───────────────────────────────────────────────

    [Fact]
    public async Task Client_Connect_IsConnectedTrue()
    {
        var client = new RealtimeClient();
        try
        {
            var ok = await client.ConnectAsync("localhost", _port);

            Assert.True(ok);
            Assert.True(client.IsConnected);
        }
        finally { await client.DisconnectAsync(); }
    }

    [Fact]
    public async Task Client_ConnectServidorOffline_IsConnectedFalseSemExcecao()
    {
        var client = new RealtimeClient();
        int portaVazia = FindFreePort(); // porta livre = ninguém escutando

        var ok = await client.ConnectAsync("localhost", portaVazia);

        Assert.False(ok);
        Assert.False(client.IsConnected);
    }

    [Fact]
    public async Task Client_Disconnect_IsConnectedFalse()
    {
        var client = new RealtimeClient();
        await client.ConnectAsync("localhost", _port);
        Assert.True(client.IsConnected);

        await client.DisconnectAsync();

        Assert.False(client.IsConnected);
    }

    [Fact]
    public async Task Client_ReconectarAposFalha_RecursosAnterioresLiberadosSemLeak()
    {
        // Garante que _ws/_cts da tentativa falha são descartados antes da segunda tentativa
        var client = new RealtimeClient();

        int portaVazia = FindFreePort();
        await client.ConnectAsync("localhost", portaVazia); // primeira tentativa falha

        var ok = await client.ConnectAsync("localhost", _port); // segunda tentativa — sucesso

        Assert.True(ok);
        Assert.True(client.IsConnected);
        await client.DisconnectAsync();
    }

    [Fact]
    public async Task Client_ReconectarMultiplasVezes_SemVazamentoDeSocket()
    {
        // Três reconexões consecutivas após falha — sem OutOfMemoryException ou ObjectDisposedException
        var client = new RealtimeClient();
        int portaVazia = FindFreePort();

        for (int i = 0; i < 3; i++)
            await client.ConnectAsync("localhost", portaVazia);

        var ok = await client.ConnectAsync("localhost", _port);
        Assert.True(ok);
        await client.DisconnectAsync();
    }

    // ── Troca de mensagens ────────────────────────────────────────────────────

    [Fact]
    public async Task Client_EnviarMensagem_ServidorRecebeViaMsgReceivedFromClient()
    {
        var client = new RealtimeClient();
        await client.ConnectAsync("localhost", _port);
        await Task.Delay(100); // aguarda handshake ser registrado no servidor

        var tcs = new TaskCompletionSource<RealtimeMessage>();
        _server.MessageReceivedFromClient += (_, msg) => tcs.TrySetResult(msg);

        await client.SendAsync(new RealtimeMessage { Type = "test-event", SenderId = "unit-test" });

        var received = await tcs.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal("test-event", received.Type);
        await client.DisconnectAsync();
    }

    [Fact]
    public async Task Server_BroadcastAsync_ClienteRecebeViaMsgReceived()
    {
        var client = new RealtimeClient();
        await client.ConnectAsync("localhost", _port);
        await Task.Delay(100); // aguarda registro

        var tcs = new TaskCompletionSource<RealtimeMessage>();
        client.MessageReceived += msg => tcs.TrySetResult(msg);

        await _server.BroadcastAsync(new RealtimeMessage { Type = "broadcast-test" });

        var received = await tcs.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal("broadcast-test", received.Type);
        await client.DisconnectAsync();
    }

    [Fact]
    public async Task Server_BroadcastNaoRetransmiteParaRemetente()
    {
        // Quando um cliente envia ao servidor, o servidor retransmite para OUTROS clientes.
        // O remetente NÃO deve receber a própria mensagem.
        var sender = new RealtimeClient();
        var receiver = new RealtimeClient();
        await sender.ConnectAsync("localhost", _port);
        await receiver.ConnectAsync("localhost", _port);
        await Task.Delay(150);

        var senderReceived = false;
        var tcs = new TaskCompletionSource();
        sender.MessageReceived += _ => { senderReceived = true; };
        receiver.MessageReceived += _ => tcs.TrySetResult();

        await sender.SendAsync(new RealtimeMessage { Type = "echo-test" });

        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await Task.Delay(100); // janela para detectar se remetente recebeu

        Assert.False(senderReceived);
        await sender.DisconnectAsync();
        await receiver.DisconnectAsync();
    }

    // ── Evento Disconnected ───────────────────────────────────────────────────

    [Fact]
    public async Task Client_ServidorCaiAbruptamente_EventoDisconnectedDisparado()
    {
        var client = new RealtimeClient();
        await client.ConnectAsync("localhost", _port);
        await Task.Delay(100);

        var tcs = new TaskCompletionSource();
        client.Disconnected += () => tcs.TrySetResult();

        await _server.StopAsync(); // para servidor abruptamente

        await tcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(client.IsConnected);
    }

    // ── ClientCount ──────────────────────────────────────────────────────────

    [Fact]
    public async Task Server_ClientCount_AtualizaAoConectarEDesconectar()
    {
        Assert.Equal(0, _server.ClientCount);

        var client = new RealtimeClient();
        await client.ConnectAsync("localhost", _port);
        await Task.Delay(100);
        Assert.Equal(1, _server.ClientCount);

        await client.DisconnectAsync();
        await Task.Delay(200); // aguarda servidor detectar fechamento
        Assert.Equal(0, _server.ClientCount);
    }

    // ── Frames WebSocket fragmentados ─────────────────────────────────────────

    [Fact]
    public async Task Server_FrameFragmentadoDeCliente_ReassembledCorretamente()
    {
        // Verifica que o novo loop do/while (!result.EndOfMessage) no servidor
        // remonta corretamente mensagens enviadas em múltiplos frames.
        using var rawClient = new ClientWebSocket();
        await rawClient.ConnectAsync(ServerUri, CancellationToken.None);
        await Task.Delay(100);

        var tcs = new TaskCompletionSource<RealtimeMessage>();
        _server.MessageReceivedFromClient += (_, msg) => tcs.TrySetResult(msg);

        var message = new RealtimeMessage { Type = "fragmented-server-test", SenderId = "raw-client" };
        var json = JsonSerializer.Serialize(message, CamelCaseOptions);
        var bytes = Encoding.UTF8.GetBytes(json);

        int mid = bytes.Length / 2;
        await rawClient.SendAsync(new ArraySegment<byte>(bytes, 0, mid),
            WebSocketMessageType.Text, endOfMessage: false, CancellationToken.None);
        await rawClient.SendAsync(new ArraySegment<byte>(bytes, mid, bytes.Length - mid),
            WebSocketMessageType.Text, endOfMessage: true, CancellationToken.None);

        var received = await tcs.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal("fragmented-server-test", received.Type);
        await rawClient.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None);
    }

    [Fact]
    public async Task Server_MensagemFragmentadaRetransmitida_ClienteRecebeCompleta()
    {
        // Um cliente raw envia mensagem fragmentada → servidor remonta → retransmite
        // para o segundo cliente → segundo cliente recebe JSON completo.
        var receiver = new RealtimeClient();
        await receiver.ConnectAsync("localhost", _port);
        await Task.Delay(100);

        var tcs = new TaskCompletionSource<RealtimeMessage>();
        receiver.MessageReceived += msg => tcs.TrySetResult(msg);

        using var senderRaw = new ClientWebSocket();
        await senderRaw.ConnectAsync(ServerUri, CancellationToken.None);
        await Task.Delay(100);

        var payload = new string('x', 1500); // payload maior para forçar múltiplos frames
        var message = new RealtimeMessage { Type = "fragmented-relay-test", Payload = payload };
        var json = JsonSerializer.Serialize(message, CamelCaseOptions);
        var bytes = Encoding.UTF8.GetBytes(json);

        // Envia em 3 frames
        int third = bytes.Length / 3;
        await senderRaw.SendAsync(new ArraySegment<byte>(bytes, 0, third),
            WebSocketMessageType.Text, endOfMessage: false, CancellationToken.None);
        await senderRaw.SendAsync(new ArraySegment<byte>(bytes, third, third),
            WebSocketMessageType.Text, endOfMessage: false, CancellationToken.None);
        await senderRaw.SendAsync(new ArraySegment<byte>(bytes, third * 2, bytes.Length - third * 2),
            WebSocketMessageType.Text, endOfMessage: true, CancellationToken.None);

        var received = await tcs.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal("fragmented-relay-test", received.Type);
        // Payload preservado após remontagem e retransmissão
        Assert.Equal(1500, received.Payload?.ToString()?.Length);

        await senderRaw.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None);
        await receiver.DisconnectAsync();
    }
}
