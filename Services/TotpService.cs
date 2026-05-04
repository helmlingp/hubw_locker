using System.Security.Cryptography;
using System.Text;

namespace hubw_locker.Services;

/// <summary>
/// RFC 6238 TOTP with a 1-hour time step. The seed is the shared secret held by both
/// the device (via policy) and the service desk tool that generates unlock codes.
/// </summary>
public static class TotpService
{
    public const int TimeStepSeconds = 3600;
    private const int Digits = 6;

    /// <summary>
    /// Validates an entered code against the current and adjacent TOTP windows.
    /// Allowing ±1 window accounts for a code generated near the hour boundary.
    /// </summary>
    public static bool Validate(string seed, string enteredCode, int windowDrift = 1)
    {
        var normalized = enteredCode.Trim();
        var now = DateTimeOffset.UtcNow;
        for (var drift = -windowDrift; drift <= windowDrift; drift++)
        {
            if (Compute(seed, now.AddSeconds(drift * TimeStepSeconds)) == normalized)
                return true;
        }
        return false;
    }

    public static string Compute(string seed, DateTimeOffset? at = null)
    {
        var keyBytes = Encoding.UTF8.GetBytes(seed);
        return ComputeHotp(keyBytes, (at ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds() / TimeStepSeconds);
    }

    private static string ComputeHotp(byte[] key, long counter)
    {
        var counterBytes = BitConverter.GetBytes(counter);
        if (BitConverter.IsLittleEndian)
            Array.Reverse(counterBytes);

        using var hmac = new HMACSHA1(key);
        var hash = hmac.ComputeHash(counterBytes);

        var offset = hash[^1] & 0x0F;
        var code = ((hash[offset] & 0x7F) << 24)
                 | ((hash[offset + 1] & 0xFF) << 16)
                 | ((hash[offset + 2] & 0xFF) << 8)
                 |  (hash[offset + 3] & 0xFF);

        return (code % (int)Math.Pow(10, Digits)).ToString().PadLeft(Digits, '0');
    }
}
