using System.Diagnostics;
using System.Management;
using System.Security.Cryptography;
using System.Text;

namespace hubw_locker.Services;

/// <summary>
/// Derives a device-specific TOTP seed and resolves the device serial number.
///
/// Seed derivation:
///   device_seed = Base64( HMAC-SHA256(master_secret, device_serial_utf8) )
///
/// This ensures every device produces a unique code even though all devices
/// share the same master secret. The admin tool performs the same derivation:
///   hubw_locker.exe --admin &lt;serial&gt;
///
/// Serial source: Win32_BIOS.SerialNumber (equivalent to PowerShell:
///   (Get-CimInstance -ClassName Win32_BIOS).SerialNumber)
/// Fallback: Environment.MachineName
/// </summary>
public static class DeviceSeedService
{
    /// <summary>Derives a Base64 seed from master secret + device serial.</summary>
    public static string Derive(byte[] masterSecret, string deviceSerial)
    {
        using var hmac = new HMACSHA256(masterSecret);
        var seedBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(deviceSerial.Trim()));
        return Convert.ToBase64String(seedBytes);
    }

    /// <summary>
    /// Returns the BIOS serial number via Win32_BIOS WMI class.
    /// Equivalent to: (Get-CimInstance -ClassName Win32_BIOS).SerialNumber
    /// Falls back to Environment.MachineName if unavailable.
    /// </summary>
    public static string GetDeviceSerial()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BIOS");
            using var results = searcher.Get();
            foreach (ManagementObject obj in results)
            {
                var serial = obj["SerialNumber"]?.ToString()?.Trim();
                if (IsValidSerial(serial))
                {
                    Debug.WriteLine($"DeviceSeedService: serial from Win32_BIOS: {serial}");
                    return serial!;
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"DeviceSeedService: WMI query failed: {ex.Message}");
        }

        var name = Environment.MachineName;
        Debug.WriteLine($"DeviceSeedService: falling back to machine name: {name}");
        return name;
    }

    private static bool IsValidSerial(string? serial) =>
        !string.IsNullOrWhiteSpace(serial) &&
        !serial.Equals("To be filled by O.E.M.", StringComparison.OrdinalIgnoreCase) &&
        !serial.Equals("Default string", StringComparison.OrdinalIgnoreCase) &&
        !serial.Equals("None", StringComparison.OrdinalIgnoreCase) &&
        !serial.Replace("-", "").Equals("FFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF", StringComparison.OrdinalIgnoreCase);

    /// <summary>Convenience: loads master secret and derives the seed for this device.</summary>
    public static string GetDeviceSeed() =>
        Derive(MasterSecretService.Load(), GetDeviceSerial());
}
