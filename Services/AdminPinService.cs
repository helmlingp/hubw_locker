using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace hubw_locker.Services;

/// <summary>
/// Verifies the admin PIN entered at the console against the SHA-256 hash stored in
/// LocalSettings.json under AdminOptions:PinHash.
///
/// The hash is computed as: SHA-256(UTF-8(pin)) → lowercase hex string.
/// To generate a hash for LocalSettings.json:
///   [System.BitConverter]::ToString(
///       [System.Security.Cryptography.SHA256]::Create().ComputeHash(
///           [System.Text.Encoding]::UTF8.GetBytes("yourpin")
///       )
///   ).Replace("-","").ToLower()
///
/// If no PinHash is configured the admin tool is unprotected (development only).
/// </summary>
public static class AdminPinService
{
    /// <summary>
    /// Verifies a PIN entered from a GUI flow.
    /// Returns true if the PIN matches, or if no PinHash is configured.
    /// </summary>
    public static bool VerifyPin(string? pin)
    {
        IConfiguration config = ConfigurationService.BuildConfiguration();
        var storedHash = config["AdminOptions:PinHash"]?.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(storedHash))
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(pin))
        {
            return false;
        }

        return Verify(pin, storedHash);
    }

    /// <summary>
    /// Prompts the admin to enter their PIN (masked). Returns true if correct or
    /// if no PinHash is configured. Returns false after <paramref name="maxAttempts"/>
    /// failed attempts.
    /// </summary>
    public static bool PromptAndVerify(int maxAttempts = 3)
    {
        IConfiguration config = ConfigurationService.BuildConfiguration();
        var storedHash = config["AdminOptions:PinHash"]?.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(storedHash))
        {
            // No PIN configured — warn but allow through (should not happen in production)
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            Console.WriteLine("  WARNING: No AdminOptions:PinHash configured. Admin tool is unprotected.");
            Console.ResetColor();
            return true;
        }

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            Console.Write($"  Enter admin PIN ({attempt}/{maxAttempts}): ");
            var pin = ReadMasked();
            Console.WriteLine();

            if (Verify(pin, storedHash))
                return true;

            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("  Incorrect PIN.");
            Console.ResetColor();
        }

        return false;
    }

    /// <summary>Returns the lowercase hex SHA-256 hash of the given PIN string.</summary>
    public static string Hash(string pin)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(pin));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static bool Verify(string pin, string storedHash)
    {
        var entered = Hash(pin);
        // Constant-time compare to avoid timing attacks
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(entered),
            Encoding.UTF8.GetBytes(storedHash));
    }

    /// <summary>Reads console input character by character, hiding each with '*'.</summary>
    private static string ReadMasked()
    {
        var sb = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
                break;
            if (key.Key == ConsoleKey.Backspace)
            {
                if (sb.Length > 0)
                {
                    sb.Remove(sb.Length - 1, 1);
                    Console.Write("\b \b");
                }
            }
            else if (key.KeyChar != '\0')
            {
                sb.Append(key.KeyChar);
                Console.Write('*');
            }
        }
        return sb.ToString();
    }
}
