using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Nexus.Protocol;

namespace Nexus.Net;

/// <summary>Creates and persists the host's self-signed TLS certificate. Clients pin its SHA-256 fingerprint.</summary>
public static class CertificateStore
{
    public static X509Certificate2 LoadOrCreate(string directory)
    {
        Directory.CreateDirectory(directory);
        var pfx = Path.Combine(directory, "host.pfx");
        var pwFile = Path.Combine(directory, "host.pw");
        if (File.Exists(pfx) && File.Exists(pwFile))
        {
            try { return new X509Certificate2(pfx, File.ReadAllText(pwFile), X509KeyStorageFlags.EphemeralKeySet); }
            catch (CryptographicException) { /* corrupt → regenerate; paired devices must re-pair */ }
        }
        var password = PairingCrypto.RandomBase64Url(24);
        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest($"CN=NexusLink-{Environment.MachineName}", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        req.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, true));
        req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { new("1.3.6.1.5.5.7.3.1") }, false));
        using var cert = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(10));
        File.WriteAllBytes(pfx, cert.Export(X509ContentType.Pfx, password));
        File.WriteAllText(pwFile, password);
        return new X509Certificate2(pfx, password, X509KeyStorageFlags.EphemeralKeySet);
    }

    public static string Fingerprint(X509Certificate2 cert) => PairingCrypto.Fingerprint(cert.RawData);
}
