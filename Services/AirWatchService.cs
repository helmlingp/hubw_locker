using System.Diagnostics;
using System.Globalization;
using Microsoft.Win32;

namespace hubw_locker.Services;

public static class AirWatchService
{
    private const string AirWatchRegPath = @"SOFTWARE\AIRWATCH\DSM";
    private const string LastSyncTimeValue = "LastSyncTime";

    /// <summary>
    /// Reads HKLM\SOFTWARE\AIRWATCH\DSM\LastSyncTime and returns it as UTC.
    /// AirWatch may store the value as an ISO 8601 string or a Windows FILETIME (int64).
    /// Returns null if the key is absent or unparseable.
    /// </summary>
    public static DateTime? GetLastSyncTime()
    {
        try
        {
            using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var key = hklm.OpenSubKey(AirWatchRegPath);
            if (key is null)
            {
                Debug.WriteLine("AirWatchService: registry key not found.");
                return null;
            }

            var raw = key.GetValue(LastSyncTimeValue);
            if (raw is null)
            {
                Debug.WriteLine("AirWatchService: LastSyncTime value not found.");
                return null;
            }

            // String value — try ISO 8601 first
            if (raw is string str)
            {
                if (DateTime.TryParse(str, null, DateTimeStyles.RoundtripKind, out var parsed))
                    return parsed.ToUniversalTime();

                // Some agents write a locale-formatted string
                if (DateTime.TryParse(str, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed2))
                    return parsed2.ToUniversalTime();
            }

            // DWORD/QWORD value — treat as Windows FILETIME (100-nanosecond intervals since 1601-01-01)
            if (raw is long filetime)
                return DateTime.FromFileTimeUtc(filetime);

            if (raw is int dword)
                return DateTime.FromFileTimeUtc((long)dword);

            Debug.WriteLine($"AirWatchService: unrecognised LastSyncTime format: {raw}");
            return null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"AirWatchService: error reading LastSyncTime — {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Returns true when the device has not synced with UEM for longer than maxOfflineDays.
    /// Returns false (not offline) when the key is missing — avoids blocking users on
    /// machines that have never had the AirWatch agent installed.
    /// </summary>
    public static bool IsOffline(int maxOfflineDays)
    {
        var lastSync = GetLastSyncTime();
        if (lastSync is null)
            return false;

        var elapsed = DateTime.UtcNow - lastSync.Value;
        var isOffline = elapsed.TotalDays > maxOfflineDays;
        Debug.WriteLine($"AirWatchService: last sync {lastSync:O}, elapsed {elapsed.TotalDays:F1} days, offline={isOffline}");
        return isOffline;
    }
}
