using System.Diagnostics;
using Microsoft.Extensions.Configuration;

namespace hubw_locker.Services;

/// <summary>
/// Validates TOTP unlock codes and enforces brute-force lockout.
///
/// Unlock codes are generated externally by service desk using the shared UnlockSeed
/// and a standard TOTP tool (6-digit, 1-hour window). The device never generates codes.
///
/// Brute-force protection: max 10 failed attempts per rolling 1-hour window. The window
/// resets automatically when a new TOTP period starts.
/// </summary>
public static class UnlockCodeService
{
    private const string DefaultSeed = "0mn1ssa2@25";
    private const string AttemptCountKey = "UnlockAttemptCount";
    private const string AttemptWindowKey = "UnlockAttemptWindowStart";
    private const int MaxAttemptsPerWindow = 10;

    private static readonly RegistryService Registry = new();

    public static bool IsValidUnlockCode(string? enteredCode)
    {
        if (string.IsNullOrWhiteSpace(enteredCode))
            return false;

        if (IsLockedOut())
            return false;

        var valid = TotpService.Validate(GetConfiguredSeed(), enteredCode);

        if (!valid)
            RecordFailedAttempt();
        else
            ResetAttemptState();

        return valid;
    }

    public static bool IsLockedOut()
    {
        var (count, windowStart) = GetAttemptState();
        if (count < MaxAttemptsPerWindow)
            return false;
        return (DateTimeOffset.UtcNow - windowStart).TotalSeconds < TotpService.TimeStepSeconds;
    }

    /// <summary>Returns how many attempts remain in the current window, or 0 if locked out.</summary>
    public static int RemainingAttempts()
    {
        var (count, windowStart) = GetAttemptState();
        if ((DateTimeOffset.UtcNow - windowStart).TotalSeconds >= TotpService.TimeStepSeconds)
            return MaxAttemptsPerWindow;
        return Math.Max(0, MaxAttemptsPerWindow - count);
    }

    private static void RecordFailedAttempt()
    {
        var (count, windowStart) = GetAttemptState();
        var now = DateTimeOffset.UtcNow;

        if ((now - windowStart).TotalSeconds >= TotpService.TimeStepSeconds)
        {
            count = 0;
            Registry.SetRegistryKey(AttemptWindowKey, now.ToString("O"));
        }

        Registry.SetRegistryKey(AttemptCountKey, (count + 1).ToString());
        Debug.WriteLine($"UnlockCodeService: failed attempt {count + 1}/{MaxAttemptsPerWindow}");
    }

    private static void ResetAttemptState()
    {
        Registry.SetRegistryKey(AttemptCountKey, "0");
        Registry.SetRegistryKey(AttemptWindowKey, DateTimeOffset.UtcNow.ToString("O"));
    }

    private static (int count, DateTimeOffset windowStart) GetAttemptState()
    {
        var countStr = Registry.GetRegistryKey(AttemptCountKey);
        var windowStr = Registry.GetRegistryKey(AttemptWindowKey);

        var count = int.TryParse(countStr, out var c) ? c : 0;
        var windowStart = DateTimeOffset.TryParse(windowStr, out var ws) ? ws : DateTimeOffset.MinValue;
        return (count, windowStart);
    }

    private static string GetConfiguredSeed()
    {
        IConfiguration config = ConfigurationService.BuildConfiguration();
        var seed = config["FreezeOptions:UnlockSeed"];
        return string.IsNullOrWhiteSpace(seed) ? DefaultSeed : seed.Trim();
    }
}
