using System.Net.WebSockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nexus.Protocol;

namespace Nexus.Net;

public sealed record ConnectedDevice(string DeviceId, string Name, string RemoteAddress, DateTimeOffset ConnectedAt);

public sealed class NexusServer : IAsyncDisposable
{
    public const int DefaultPort = 47800;
    private static readonly TimeSpan HandshakeTimeout = TimeSpan.FromSeconds(10);

    private readonly X509Certificate2 _cert;
    private readonly PairedDeviceStore _store;
    private readonly ILogger _log;
    private readonly Dictionary<string, ConnectedDevice> _connected = new();
    private readonly object _gate = new();
    private WebApplication? _app;

    public NexusServer(X509Certificate2 cert, PairedDeviceStore store, ILogger log, string serverName)
    {
        _cert = cert; _store = store; _log = log; ServerName = serverName;
        Fingerprint = CertificateStore.Fingerprint(cert);
    }

    public string ServerName { get; }
    public string Fingerprint { get; }
    public int Port { get; private set; }
    public bool IsRunning => _app is not null;
    public PairingSession? Pairing { get; private set; }

    public event Action? StateChanged;

    public IReadOnlyList<ConnectedDevice> Connected { get { lock (_gate) return _connected.Values.ToList(); } }

    public PairingSession StartPairing() { Pairing = new PairingSession(); StateChanged?.Invoke(); return Pairing; }

    public async Task StartAsync(int port = DefaultPort)
    {
        if (_app is not null) return;
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => k.ListenAnyIP(port, o =>
        {
            o.Protocols = HttpProtocols.Http1;
            o.UseHttps(_cert);
        }));
        var app = builder.Build();
        app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(20) });
        app.Map("/ws", async ctx =>
        {
            if (!ctx.WebSockets.IsWebSocketRequest) { ctx.Response.StatusCode = 400; return; }
            using var ws = await ctx.WebSockets.AcceptWebSocketAsync();
            await HandleAsync(ws, ctx.Connection.RemoteIpAddress?.ToString() ?? "?", ctx.RequestAborted);
        });
        await app.StartAsync();
        _app = app; Port = port;
        _log.LogInformation("Nexus server listening on :{Port}, fingerprint {Fp}", port, Fingerprint);
        StateChanged?.Invoke();
    }

    public async Task StopAsync()
    {
        if (_app is null) return;
        await _app.StopAsync(); await _app.DisposeAsync(); _app = null;
        lock (_gate) _connected.Clear();
        StateChanged?.Invoke();
    }

    private async Task HandleAsync(WebSocket ws, string remote, CancellationToken ct)
    {
        string? deviceId = null;
        try
        {
            var serverNonce = PairingCrypto.RandomBase64Url(16);
            await SendAsync(ws, new Envelope(MessageTypes.Challenge, new JsonObject
            { ["serverNonce"] = serverNonce, ["serverName"] = ServerName, ["protocol"] = Envelope.CurrentVersion }), ct);

            using var hsCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            hsCts.CancelAfter(HandshakeTimeout);
            var first = await ReceiveAsync(ws, hsCts.Token);
            if (first is null) return;

            var p = first.Payload;
            var id = p["deviceId"]?.GetValue<string>();
            var clientNonce = p["clientNonce"]?.GetValue<string>();
            var proof = p["proof"]?.GetValue<string>();
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(clientNonce) || string.IsNullOrEmpty(proof) || id.Length > 64)
            { await FailAsync(ws, "bad_request", "Missing or invalid fields.", ct); return; }

            if (first.Type == MessageTypes.PairRequest)
            {
                var name = p["deviceName"]?.GetValue<string>() ?? "Android device";
                var method = p["method"]?.GetValue<string>() ?? "secret";
                var session = Pairing;
                if (session is null || !session.TryRedeem(method, proof, serverNonce, clientNonce, Fingerprint, id))
                { _log.LogWarning("Pairing rejected from {Remote}", remote); StateChanged?.Invoke(); await FailAsync(ws, "pairing_failed", "Pairing rejected.", ct); return; }
                var token = _store.Add(id, name[..Math.Min(name.Length, 64)]);
                Pairing = null;
                await SendAsync(ws, new Envelope(MessageTypes.PairOk, new JsonObject { ["token"] = token }), ct);
            }
            else if (first.Type == MessageTypes.Auth)
            {
                var dev = _store.Find(id);
                var expected = dev is null ? "" : PairingCrypto.Proof(Base64Url.Decode(dev.TokenBase64Url),
                    PairingCrypto.AuthLabel, serverNonce, clientNonce, Fingerprint, id);
                if (dev is null || !PairingCrypto.ProofEquals(expected, proof))
                { _log.LogWarning("Auth rejected from {Remote}", remote); await FailAsync(ws, "auth_failed", "Not paired or invalid proof.", ct); return; }
                await SendAsync(ws, new Envelope(MessageTypes.AuthOk, new JsonObject()), ct);
            }
            else { await FailAsync(ws, "bad_request", "Expected pair_request or auth.", ct); return; }

            deviceId = id;
            var dto = _store.Find(id)!;
            lock (_gate) _connected[id] = new ConnectedDevice(id, dto.Name, remote, DateTimeOffset.UtcNow);
            _store.Touch(id);
            StateChanged?.Invoke();

            while (ws.State == WebSocketState.Open)
            {
                var msg = await ReceiveAsync(ws, ct);
                if (msg is null) break;
                switch (msg.Type)
                {
                    case MessageTypes.Ping:
                        await SendAsync(ws, new Envelope(MessageTypes.Pong, new JsonObject
                        { ["t"] = msg.Payload["t"]?.DeepClone(), ["serverTime"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }), ct);
                        break;
                    case MessageTypes.Bye: return;
                    default:
                        await SendAsync(ws, Envelope.Error("unknown_type", $"Unsupported message type '{msg.Type}'."), ct);
                        break;
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (WebSocketException) { }
        catch (Exception ex) { _log.LogError(ex, "Connection error from {Remote}", remote); }
        finally
        {
            if (deviceId is not null) { lock (_gate) _connected.Remove(deviceId); StateChanged?.Invoke(); }
        }
    }

    private static async Task FailAsync(WebSocket ws, string code, string message, CancellationToken ct)
    {
        await SendAsync(ws, Envelope.Error(code, message), ct);
        try { await ws.CloseAsync(WebSocketCloseStatus.PolicyViolation, code, CancellationToken.None); } catch { }
    }

    private static Task SendAsync(WebSocket ws, Envelope e, CancellationToken ct) =>
        ws.SendAsync(Encoding.UTF8.GetBytes(e.Serialize()), WebSocketMessageType.Text, true, ct);

    private static async Task<Envelope?> ReceiveAsync(WebSocket ws, CancellationToken ct)
    {
        var buf = new byte[Envelope.MaxFrameBytes];
        var count = 0;
        while (true)
        {
            var r = await ws.ReceiveAsync(new ArraySegment<byte>(buf, count, buf.Length - count), ct);
            if (r.MessageType == WebSocketMessageType.Close) return null;
            count += r.Count;
            if (r.EndOfMessage) break;
            if (count >= buf.Length) { await ws.CloseAsync(WebSocketCloseStatus.MessageTooBig, "too big", CancellationToken.None); return null; }
        }
        return Envelope.TryParse(Encoding.UTF8.GetString(buf, 0, count), out var env) ? env : Envelope.Error("bad_json", "Invalid envelope.");
    }

    public async ValueTask DisposeAsync() => await StopAsync();
}
