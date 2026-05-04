using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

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
/// Serial lookup order:
///   1. HKLM\SOFTWARE\AirWatchMDM\AppDeploymentAgent\Status\DeviceSerialNumber
///   2. HKLM\HARDWARE\DESCRIPTION\System\BIOS\BaseBoardSerialNumber
///   3. HKLM\HARDWARE\DESCRIPTION\System\BIOS\BIOSSerialNumber
///   4. Environment.MachineName
/// </summary>
public static class DeviceSeedService
{
    private const string AirWatchStatusPath = @"SOFTWARE\AirWatchMDM\AppDeploymentAgent\Status";
    private const string BiosPath = @"HARDWARE\DESCRIPTION\System\BIOS";

    /// <summary>Derives a Base64 seed from master secret + device serial.</summary>
    public static string Derive(byte[] masterSecret, string deviceSerial)
    {
        using var hmac = new HMACSHA256(masterSecret);
        var seedBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(deviceSerial.Trim()));
        return Convert.ToBase64String(seedBytes);
    }

    /// <summary>Returns the device serial, used as both the display code and the HMAC input.</summary>
    public static string GetDeviceSerial()
    {
        var serial = ReadReg(AirWatchStatusPath, "DeviceSerialNumber");
        if (!string.IsNullOrWhiteSpace(serial))
        {
            Debug.WriteLine($"DeviceSeedService: serial from AirWatch registry: {serial}");
            return serial.Trim();
        }

        serial = ReadReg(BiosPath, "BaseBoardSerialNumber")
              ?? ReadReg(BiosPath, "BIOSSerialNumber");

        if (!string.IsNullOrWhiteSpace(serial) &&
            !serial.Equals("To be filled by O.E.M.", StringComparison.OrdinalIgnoreCase) &&
            !serial.Equals("Default string", StringComparison.OrdinalIgnoreCase))
        {
            Debug.WriteLine($"DeviceSeedService: serial from BIOS registry: {serial}");
            return serial.Trim();
        }

        var name = Environment.MachineName;
        Debug.WriteLine($"DeviceSeedService: falling back to machine name: {name}");
        return name;
    }

    /// <summary>Convenience: loads master secret and derives the seed for this device.</summary>
    public static string GetDeviceSeed() =>
        Derive(MasterSecretService.Load(), GetDeviceSerial());

    private static string? ReadReg(string subKey, string valueName)
    {
        try
        {
            using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var key = hklm.OpenSubKey(subKey);
            return key?.GetValue(valueName) as string;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"DeviceSeedService: registry read error ({subKey}\\{valueName}) — {ex.Message}");
            return null;
        }
    }
}
