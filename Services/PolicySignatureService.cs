using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace hubw_locker.Services;

/// <summary>
/// Verifies ECDSA-P256 (SHA-256) detached signatures on compliance-policy.json.
///
/// Key generation (run once by the policy admin):
///   openssl ecparam -name prime256v1 -genkey -noout -out policy-key.pem
///   openssl ec -in policy-key.pem -pubout -out policy-pub.pem
///   # Base64-encode the DER public key for LocalSettings.json:
///   openssl ec -in policy-key.pem -pubout -outform DER | base64 -w0
///
/// Signing a policy file:
///   # Remove signature field, canonicalize, then sign:
///   openssl dgst -sha256 -sign policy-key.pem canonical.json | base64 -w0
///
/// Store the base64 public key in LocalSettings.json under PolicyOptions:PublicKey.
/// Leave it empty to skip verification (development / unsigned policies are rejected).
/// </summary>
public static class PolicySignatureService
{
    public static bool Verify(string rawJson, string signatureBase64)
    {
        if (string.IsNullOrWhiteSpace(signatureBase64) ||
            signatureBase64.StartsWith("REPLACE_WITH", StringComparison.Ordinal))
        {
            Debug.WriteLine("PolicySignatureService: no valid signature present — policy rejected.");
            return false;
        }

        var publicKeyB64 = GetPublicKey();
        if (string.IsNullOrWhiteSpace(publicKeyB64))
        {
            Debug.WriteLine("PolicySignatureService: no public key configured — policy rejected.");
            return false;
        }

        try
        {
            var canonical = CanonicalizeJson(rawJson);
            var dataBytes = Encoding.UTF8.GetBytes(canonical);
            var sigBytes = Convert.FromBase64String(signatureBase64);
            var keyBytes = Convert.FromBase64String(publicKeyB64);

            using var ecdsa = ECDsa.Create();
            ecdsa.ImportSubjectPublicKeyInfo(keyBytes, out _);
            var valid = ecdsa.VerifyData(dataBytes, sigBytes, HashAlgorithmName.SHA256);
            Debug.WriteLine($"PolicySignatureService: signature {(valid ? "valid" : "INVALID")}.");
            return valid;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"PolicySignatureService: verification error — {ex.Message}");
            return false;
        }
    }

    private static string GetPublicKey()
    {
        var config = ConfigurationService.BuildConfiguration();
        return config["PolicyOptions:PublicKey"] ?? string.Empty;
    }

    /// <summary>
    /// Produces a deterministic JSON string: top-level keys sorted, "signature" excluded,
    /// no whitespace. Nested objects and arrays are serialised as-is (order preserved).
    /// </summary>
    private static string CanonicalizeJson(string rawJson)
    {
        using var doc = JsonDocument.Parse(rawJson);
        var sorted = new SortedDictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var prop in doc.RootElement.EnumerateObject())
        {
            if (prop.Name != "signature")
                sorted[prop.Name] = prop.Value;
        }
        return JsonSerializer.Serialize(sorted, new JsonSerializerOptions { WriteIndented = false });
    }
}
