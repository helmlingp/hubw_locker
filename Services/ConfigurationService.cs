using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Extensions.Configuration;

namespace hubw_locker.Services;

public class ConfigurationService
{
    private static IConfiguration? _configuration;

    /// <summary>
    /// Builds the layered configuration in priority order (highest last wins):
    ///   1. LocalSettings.json (base defaults, shipped with the app)
    ///   2. C:\ProgramData\hubw_locker\policy.json (optional LocalSettings-format override pushed by UEM)
    ///   3. C:\ProgramData\hubw_locker\compliance-policy.json (optional UEM compliance policy with signature verification)
    ///   4. Environment variables
    /// </summary>
    public static IConfiguration BuildConfiguration(bool reload = false)
    {
        if (!reload && _configuration is not null)
            return _configuration;

        var builder = new ConfigurationBuilder();

        // Layer 1: base defaults
        var baseSettings = EnsureSettingsFileExists("LocalSettings.json");
        if (baseSettings is not null)
            builder.AddJsonFile(baseSettings, optional: false, reloadOnChange: true);

        // Layer 2: UEM-pushed LocalSettings-format override (same key schema, no signature needed)
        var overridePath = UemPolicyPath("policy.json");
        if (File.Exists(overridePath))
        {
            builder.AddJsonFile(overridePath, optional: true, reloadOnChange: true);
            Debug.WriteLine($"ConfigurationService: loading UEM override policy from {overridePath}");
        }

        // Layer 3: UEM-pushed compliance-policy.json (distinct schema, signature verified, mapped to standard keys)
        var compliancePolicyPath = UemPolicyPath("compliance-policy.json");
        if (File.Exists(compliancePolicyPath))
        {
            builder.Add(new CompliancePolicyConfigurationSource(compliancePolicyPath));
            Debug.WriteLine($"ConfigurationService: loading compliance policy from {compliancePolicyPath}");
        }

        // Layer 4: environment variables (useful for CI / testing)
        builder.AddEnvironmentVariables();

        _configuration = builder.Build();
        return _configuration;
    }

    /// <summary>
    /// Returns the standard UEM-writable path: C:\ProgramData\hubw_locker\{fileName}.
    /// UEM Custom Profiles should deliver files to this directory.
    /// </summary>
    public static string UemPolicyPath(string fileName) =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "hubw_locker",
            fileName);

    private static string? EnsureSettingsFileExists(string settingsFileName)
    {
        var currentDir = Directory.GetCurrentDirectory();
        var appDir = AppDomain.CurrentDomain.BaseDirectory;

        var currentDirPath = Path.Combine(currentDir, settingsFileName);
        var appDirPath = Path.Combine(appDir, settingsFileName);

        if (!File.Exists(currentDirPath) && File.Exists(appDirPath))
        {
            try
            {
                File.Copy(appDirPath, currentDirPath, overwrite: false);
                Debug.WriteLine($"ConfigurationService: exported {settingsFileName} to {currentDirPath}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ConfigurationService: failed to export {settingsFileName} — {ex.Message}");
            }
        }

        if (File.Exists(currentDirPath))
        {
            Debug.WriteLine($"ConfigurationService: loading {settingsFileName} from {currentDirPath}");
            return currentDirPath;
        }

        if (File.Exists(appDirPath))
        {
            Debug.WriteLine($"ConfigurationService: loading {settingsFileName} from {appDirPath}");
            return appDirPath;
        }

        Debug.WriteLine($"ConfigurationService: {settingsFileName} not found.");
        return null;
    }
}
