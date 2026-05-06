using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace hubw_locker.Services;

/// <summary>
/// Loads the master secret used to derive per-device TOTP seeds.
///
/// The master secret is always the raw DER bytes of the compliance certificate
/// (cert.RawData — the public certificate). This means:
///   - Devices only need the PUBLIC certificate installed (no private key).
///   - The admin workstation uses the same public cert bytes (from a cert PEM
///     file or from a cert store) to derive identical per-device TOTP seeds.
///   - Per-device seeds are unique: seed = HMAC-SHA256(cert.RawData, serial).
///     A code generated for serial A cannot unlock serial B.
///
/// Priority order:
///   1. Certificate in LocalMachine\My or CurrentUser\My store matching the
///      configured friendly name (default: "hubw_locker_compliance").
///      Always uses cert.RawData — private key is never required or used.
///   2. Certificate PEM file named "{friendlyName}.pem" in the app directory
///      or current directory.
///   3. LockOptions:UnlockSeed from LocalSettings.json as UTF-8 bytes.
///
/// In production: deploy the PUBLIC certificate to devices via UEM/MDM.
/// Only the admin workstation (service desk) needs the full cert with private
/// key, but even there only cert.RawData is used as the TOTP master secret.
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

                // Always use the raw DER bytes of the public certificate.
                // Devices only need the public cert — no private key required.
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

                // Certificate PEM — use raw DER bytes as master secret
                try
                {
                    using var cert = X509Certificate2.CreateFromPem(pem);
                    Debug.WriteLine($"MasterSecretService: loaded cert from PEM {path}.");
                    return cert.RawData;
                }
                catch { /* not a cert PEM */ }

                Debug.WriteLine($"MasterSecretService: PEM at {path} is not a recognised certificate PEM.");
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
        var seed = config["LockOptions:UnlockSeed"] ?? string.Empty;
        return Encoding.UTF8.GetBytes(seed);
    }

    private static string GetConfiguredFriendlyName()
    {
        IConfiguration config = ConfigurationService.BuildConfiguration();
        var name = config["LockOptions:CertFriendlyName"];
        return string.IsNullOrWhiteSpace(name) ? DefaultFriendlyName : name.Trim();
    }
}
