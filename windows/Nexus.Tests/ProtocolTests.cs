using System.Text.Json;
using System.Text.Json.Nodes;
using Nexus.Net;
using Nexus.Protocol;
using Xunit;

namespace Nexus.Tests;

public class ProtocolTests
{
    private static JsonElement Vectors() =>
        JsonDocument.Parse(File.ReadAllText("test-vectors.json")).RootElement;

    [Fact]
    public void Proofs_match_cross_language_test_vectors()
    {
        var v = Vectors(); var e = v.GetProperty("expected");
        string S(string n) => v.GetProperty(n).GetString()!;
        var secret = Base64Url.Decode(S("pairSecretBase64Url"));
        var token = Base64Url.Decode(S("token"));
        Assert.Equal(e.GetProperty("pairProofSecret").GetString(),
            PairingCrypto.Proof(secret, PairingCrypto.PairLabel, S("serverNonce"), S("clientNonce"), S("fingerprint"), S("deviceId")));
        Assert.Equal(e.GetProperty("pairProofPin").GetString(),
            PairingCrypto.Proof(System.Text.Encoding.UTF8.GetBytes(S("pin")), PairingCrypto.PairLabel, S("serverNonce"), S("clientNonce"), S("fingerprint"), S("deviceId")));
        Assert.Equal(e.GetProperty("authProof").GetString(),
            PairingCrypto.Proof(token, PairingCrypto.AuthLabel, S("serverNonce"), S("clientNonce"), S("fingerprint"), S("deviceId")));
    }

    [Fact]
    public void Envelope_roundtrips()
    {
        var env = new Envelope(MessageTypes.Ping, new JsonObject { ["t"] = 42 });
        Assert.True(Envelope.TryParse(env.Serialize(), out var back));
        Assert.Equal("ping", back!.Type);
        Assert.Equal(42, back.Payload["t"]!.GetValue<int>());
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("{}")]
    [InlineData("{\"v\":2,\"type\":\"ping\"}")]
    [InlineData("[1,2]")]
    public void Envelope_rejects_garbage(string json) => Assert.False(Envelope.TryParse(json, out _));

    [Fact]
    public void Envelope_rejects_oversized_frames() =>
        Assert.False(Envelope.TryParse(new string(' ', Envelope.MaxFrameBytes + 1), out _));

    [Fact]
    public void Base64Url_roundtrips()
    {
        var data = Enumerable.Range(0, 33).Select(i => (byte)(i * 7)).ToArray();
        Assert.Equal(data, Base64Url.Decode(Base64Url.Encode(data)));
    }
}

public class PairingSessionTests
{
    private static string Proof(PairingSession s, string method, string fp = "fp") =>
        PairingCrypto.Proof(method == "pin" ? System.Text.Encoding.UTF8.GetBytes(s.Pin) : s.Secret,
            PairingCrypto.PairLabel, "sn", "cn", fp, "dev");

    [Fact]
    public void Secret_and_pin_both_redeem_once()
    {
        var s = new PairingSession();
        Assert.True(s.TryRedeem("secret", Proof(s, "secret"), "sn", "cn", "fp", "dev"));
        Assert.False(s.TryRedeem("secret", Proof(s, "secret"), "sn", "cn", "fp", "dev")); // single use
        var s2 = new PairingSession();
        Assert.True(s2.TryRedeem("pin", Proof(s2, "pin"), "sn", "cn", "fp", "dev"));
    }

    [Fact]
    public void Wrong_fingerprint_is_rejected_channel_binding()
    {
        var s = new PairingSession();
        Assert.False(s.TryRedeem("secret", Proof(s, "secret", fp: "attacker-cert"), "sn", "cn", "fp", "dev"));
    }

    [Fact]
    public void Locks_after_max_failed_attempts()
    {
        var s = new PairingSession();
        for (var i = 0; i < PairingSession.MaxAttempts; i++) s.TryRedeem("pin", "bad", "sn", "cn", "fp", "dev");
        Assert.False(s.IsActive);
        Assert.False(s.TryRedeem("pin", Proof(s, "pin"), "sn", "cn", "fp", "dev"));
    }

    [Fact]
    public void Expires()
    {
        var now = DateTimeOffset.UtcNow;
        var s = new PairingSession(() => now);
        now += PairingSession.Lifetime + TimeSpan.FromSeconds(1);
        Assert.False(s.IsActive);
    }
}

public class PairedDeviceStoreTests
{
    [Fact]
    public void Add_find_rename_forget_persist()
    {
        var path = Path.Combine(Path.GetTempPath(), $"nexus-{Guid.NewGuid():N}.json");
        try
        {
            var a = new PairedDeviceStore(path);
            var token = a.Add("d1", "Pixel");
            var b = new PairedDeviceStore(path);
            Assert.Equal(token, b.Find("d1")!.TokenBase64Url);
            b.Rename("d1", "My Phone");
            Assert.Equal("My Phone", new PairedDeviceStore(path).Find("d1")!.Name);
            b.Forget("d1");
            Assert.Null(new PairedDeviceStore(path).Find("d1"));
        }
        finally { File.Delete(path); }
    }
}
