using System.Security.Cryptography;
using System.Text;

namespace Nexus.Protocol;

public static class PairingCrypto
{
    public const string PairLabel = "nexus-pair-v1";
    public const string AuthLabel = "nexus-auth-v1";

    public static string Proof(byte[] key, string label, string serverNonce, string clientNonce,
                               string fingerprint, string deviceId)
    {
        var msg = Encoding.UTF8.GetBytes(string.Join('|', label, serverNonce, clientNonce, fingerprint, deviceId));
        return Convert.ToHexString(HMACSHA256.HashData(key, msg)).ToLowerInvariant();
    }

    public static bool ProofEquals(string a, string b) =>
        CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(a), Encoding.ASCII.GetBytes(b));

    public static string RandomBase64Url(int bytes) => Base64Url.Encode(RandomNumberGenerator.GetBytes(bytes));

    public static string RandomPin() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    public static string Fingerprint(byte[] certificateDer) =>
        Convert.ToHexString(SHA256.HashData(certificateDer)).ToLowerInvariant();
}

public static class Base64Url
{
    public static string Encode(byte[] data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static byte[] Decode(string s)
    {
        var t = s.Replace('-', '+').Replace('_', '/');
        t = t.PadRight(t.Length + (4 - t.Length % 4) % 4, '=');
        return Convert.FromBase64String(t);
    }
}
