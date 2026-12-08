using System.Web;
using Nexus.Protocol;

namespace Nexus.Net;

/// <summary>A short-lived pairing window: one-time secret (QR) + 6-digit PIN, with attempt limiting.</summary>
public sealed class PairingSession
{
    public const int MaxAttempts = 5;
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private readonly Func<DateTimeOffset> _clock;
    private int _failures;
    private bool _consumed;
    private readonly object _gate = new();

    public byte[] Secret { get; }
    public string SecretBase64Url { get; }
    public string Pin { get; }
    public DateTimeOffset ExpiresAt { get; }

    public PairingSession(Func<DateTimeOffset>? clock = null, string? pin = null)
    {
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
        Secret = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
        SecretBase64Url = Base64Url.Encode(Secret);
        Pin = pin ?? PairingCrypto.RandomPin();
        ExpiresAt = _clock() + Lifetime;
    }

    public bool IsActive { get { lock (_gate) return !_consumed && _failures < MaxAttempts && _clock() < ExpiresAt; } }

    /// <summary>Returns true and consumes the session if the proof matches either the secret or the PIN.</summary>
    public bool TryRedeem(string method, string proof, string serverNonce, string clientNonce,
                          string fingerprint, string deviceId)
    {
        lock (_gate)
        {
            if (_consumed || _failures >= MaxAttempts || _clock() >= ExpiresAt) return false;
            var key = method == "pin" ? System.Text.Encoding.UTF8.GetBytes(Pin) : Secret;
            var expected = PairingCrypto.Proof(key, PairingCrypto.PairLabel, serverNonce, clientNonce, fingerprint, deviceId);
            if (!PairingCrypto.ProofEquals(expected, proof)) { _failures++; return false; }
            _consumed = true;
            return true;
        }
    }

    public string BuildUri(string host, int port, string fingerprint, string serverName) =>
        $"nexus://pair?host={HttpUtility.UrlEncode(host)}&port={port}&secret={SecretBase64Url}" +
        $"&fp={fingerprint}&name={HttpUtility.UrlEncode(serverName)}";
}
