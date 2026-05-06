using System.Diagnostics;
using Microsoft.Win32;

namespace hubw_locker.Services;

/// <summary>
/// General-purpose HKLM registry accessor.
///
/// Static convenience methods (WriteValue, ReadValue, DeleteKeyPath) that take only
/// a valueName operate on AppKeyPath (the app's own subkey from LocalSettingsOptions:RegistryKey).
///
/// ReadValue / ReadRawValue overloads that take an explicit subKey read arbitrary
/// HKLM paths and are used by services that access third-party locations (e.g. AirWatchService).
/// </summary>
public static class RegistryService
{
    private const RegistryHive RootHive = RegistryHive.LocalMachine;

    /// <summary>
    /// The app's own HKLM subkey path, sourced from LocalSettingsOptions:RegistryKey.
    /// </summary>
    public static string AppKeyPath { get; } =
        (ConfigurationService.BuildConfiguration()["LocalSettingsOptions:RegistryKey"]
         ?? @"HKEY_LOCAL_MACHINE\SOFTWARE\hubw_locker")
        .Replace("HKEY_LOCAL_MACHINE\\", string.Empty, StringComparison.OrdinalIgnoreCase);

    // ── App key helpers (operate on AppKeyPath) ────────────────────────────

    /// <summary>Writes a string value to the app's own registry subkey.</summary>
    public static void WriteValue(string valueName, string value)
    {
        try
        {
            using var key = RegistryKey.OpenBaseKey(RootHive, RegistryView.Registry64);
            using var subKey = key.OpenSubKey(AppKeyPath, writable: true)
                            ?? key.CreateSubKey(AppKeyPath);
            subKey?.SetValue(valueName, value, RegistryValueKind.String);
            Debug.WriteLine($"RegistryService: set {AppKeyPath}\\{valueName} = {value}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"RegistryService: error setting {valueName} — {ex.Message}");
        }
    }

    /// <summary>Deletes the entire app registry subkey tree.</summary>
    public static void DeleteKeyPath(string subKey)
    {
        try
        {
            using var key = RegistryKey.OpenBaseKey(RootHive, RegistryView.Registry64);
            key.DeleteSubKeyTree(subKey, throwOnMissingSubKey: false);
            Debug.WriteLine($"RegistryService: deleted {subKey}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"RegistryService: error deleting key path — {ex.Message}");
        }
    }

    // ── Generic HKLM helpers ───────────────────────────────────────────────

    /// <summary>Reads a string value from any HKLM subkey.</summary>
    public static string? ReadValue(string subKey, string valueName)
    {
        try
        {
            using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var key = hklm.OpenSubKey(subKey);
            return key?.GetValue(valueName) as string;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"RegistryService: error reading {subKey}\\{valueName} — {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Reads a raw (object) value from any HKLM subkey.
    /// Use when the value type may be int, long, or string (e.g. AirWatch FILETIME).
    /// </summary>
    public static object? ReadRawValue(string subKey, string valueName)
    {
        try
        {
            using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var key = hklm.OpenSubKey(subKey);
            return key?.GetValue(valueName);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"RegistryService: error reading {subKey}\\{valueName} — {ex.Message}");
            return null;
        }
    }
}