using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace hubw_locker.Services;

/// <summary>
/// Loads the master secret used to derive per-device TOTP seeds.
///
/// Priority order:
///   1. Certificate in LocalMachine\My or CurrentUser\My store matching the configured
///      friendly name (default: "hubw_locker_compliance"). Private key bytes are used
///      when exportable; falls back to raw DER cert bytes otherwise.
///   2. PEM file named "{friendlyName}.pem" in the app directory or current directory.
///      Supports RSA/ECDSA private key PEMs and certificate PEMs.
///   3. FreezeOptions:UnlockSeed from LocalSettings.json as UTF-8 bytes.
///
/// The same secret must be available on the admin workstation (same cert installed,
/// same PEM file present, or same UnlockSeed in config) so the --admin CLI can
/// derive the identical per-device seed from a device serial number.
/// </summary>
public static class MasterSecretService
{
    public const string DefaultFriendlyName = "hubw_locker_compliance";

    public static byte[] Load()
    {
        var friendlyName = GetConfiguredFriendlyName();

        var secret = TryLoadFromCertStore(friendlyName);
        if (secret is not null)
        {
            Debug.WriteLine($"MasterSecretService: loaded from cert store (friendly name '{friendlyName}').");
            return secret;
        }

        secret = TryLoadFromPemFile(friendlyName);
        if (secret is not null)
        {
            Debug.WriteLine($"MasterSecretService: loaded from PEM file.");
            return secret;
        }

        Debug.WriteLine("MasterSecretService: falling back to UnlockSeed.");
        return LoadFromUnlockSeed();
    }

    private static byte[]? TryLoadFromCertStore(string friendlyName)
    {
        foreach (var location in new[] { StoreLocation.LocalMachine, StoreLocation.CurrentUser })
        {
            try
            {
                using var store = new X509Store(StoreName.My, location);
                store.Open(OpenFlags.ReadOnly);

                var cert = store.Certificates
                    .Cast<X509Certificate2>()
                    .Where(c => string.Equals(c.FriendlyName, friendlyName, StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(c => c.NotAfter)
                    .FirstOrDefault();

                if (cert is null) continue;

                // Prefer private key bytes — harder to extract than the public cert DER
                if (cert.HasPrivateKey)
                {
                    var keyBytes = TryExportPrivateKey(cert);
                    if (keyBytes is not null) return keyBytes;
                }

                // Fallback: raw DER of the cert (public, but consistent across all
                // devices that received the same UEM-deployed cert)
                return cert.RawData;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"MasterSecretService: cert store ({location}) error — {ex.Message}");
            }
        }
        return null;
    }

    private static byte[]? TryLoadFromPemFile(string friendlyName)
    {
        var appDir = AppDomain.CurrentDomain.BaseDirectory;
        var cwd = Directory.GetCurrentDirectory();

        var candidates = new[]
        {
            Path.Combine(appDir, $"{friendlyName}.pem"),
            Path.Combine(cwd,    $"{friendlyName}.pem"),
            Path.Combine(appDir, $"{DefaultFriendlyName}.pem"),
            Path.Combine(cwd,    $"{DefaultFriendlyName}.pem"),
        }.Distinct();

        foreach (var path in candidates)
        {
            if (!File.Exists(path)) continue;
            try
            {
                var pem = File.ReadAllText(path);

                // RSA private key
                try { var rsa = RSA.Create(); rsa.ImportFromPem(pem); return rsa.ExportRSAPrivateKey(); }
                catch { /* not RSA private key */ }

                // ECDSA private key
                try { var ec = ECDsa.Create(); ec.ImportFromPem(pem); return ec.ExportECPrivateKey(); }
                catch { /* not ECDSA private key */ }

                // Certificate (use raw DER bytes)
                try
                {
                    using var cert = X509Certificate2.CreateFromPem(pem);
                    return cert.RawData;
                }
                catch { /* not a cert PEM */ }

                Debug.WriteLine($"MasterSecretService: PEM at {path} is not a recognised key or cert format.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"MasterSecretService: error reading {path} — {ex.Message}");
            }
        }
        return null;
    }

    private static byte[] LoadFromUnlockSeed()
    {
        IConfiguration config = ConfigurationService.BuildConfiguration();
        var seed = config["FreezeOptions:UnlockSeed"] ?? string.Empty;
        return Encoding.UTF8.GetBytes(seed);
    }

    private static byte[]? TryExportPrivateKey(X509Certificate2 cert)
    {
        try
        {
            using var rsa = cert.GetRSAPrivateKey();
            if (rsa is not null) return rsa.ExportRSAPrivateKey();
        }
        catch { /* key not exportable */ }

        try
        {
            using var ec = cert.GetECDsaPrivateKey();
            if (ec is not null) return ec.ExportECPrivateKey();
        }
        catch { /* key not exportable */ }

        return null;
    }

    private static string GetConfiguredFriendlyName()
    {
        IConfiguration config = ConfigurationService.BuildConfiguration();
        var name = config["FreezeOptions:CertFriendlyName"];
        return string.IsNullOrWhiteSpace(name) ? DefaultFriendlyName : name.Trim();
    }
}
