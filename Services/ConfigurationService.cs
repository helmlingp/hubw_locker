using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Extensions.Configuration;

namespace hubw_locker.Services;

public class ConfigurationService
{
    private static IConfiguration? _configuration;
    private static IConfiguration? _localSettingsConfiguration;
    private static string AppDirPath => AppDomain.CurrentDomain.BaseDirectory;

    /// <summary>
    /// Builds the layered configuration in priority order (highest last wins):
    ///   1. LocalSettings.json (base defaults, shipped with the app)
    ///   2. compliance_policy.json in the hubw_locker.exe directory (optional per-device OutOfCompliance override)
    ///   3. Environment variables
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

        // Layer 2: compliance_policy.json in current directory — overrides OutOfComplianceOptions
        var compliancePolicyLocal = FindLocalFile("compliance_policy.json");
        if (compliancePolicyLocal is not null)
        {
            builder.AddJsonFile(compliancePolicyLocal, optional: true, reloadOnChange: true);
            Debug.WriteLine($"ConfigurationService: loading local compliance policy override from {compliancePolicyLocal}");
        }

        // Layer 3: environment variables (useful for CI / testing)
        builder.AddEnvironmentVariables();

        _configuration = builder.Build();
        return _configuration;
    }

    /// <summary>
    /// Builds configuration from LocalSettings.json only (no policy override layers).
    /// Prefer this when UI text must come strictly from the LocalSettings LockOptions section.
    /// Uses the file next to hubw_locker.exe.
    /// </summary>
    public static IConfiguration BuildLocalSettingsOnlyConfiguration(bool reload = false)
    {
        if (!reload && _localSettingsConfiguration is not null)
            return _localSettingsConfiguration;

        var builder = new ConfigurationBuilder();

        var appDirPath = Path.Combine(AppDirPath, "LocalSettings.json");
        builder.AddJsonFile(appDirPath, optional: false, reloadOnChange: true);

        _localSettingsConfiguration = builder.Build();
        return _localSettingsConfiguration;
    }

    /// <summary>
    /// Returns the path to <paramref name="fileName"/> if it exists in the application base
    /// directory (the hubw_locker.exe folder). Returns null if not found.
    /// </summary>
    private static string? FindLocalFile(string fileName)
    {
        var appDirPath = Path.Combine(AppDirPath, fileName);
        if (File.Exists(appDirPath))
            return appDirPath;

        return null;
    }

    private static string? EnsureSettingsFileExists(string settingsFileName)
    {
        var appDirPath = Path.Combine(AppDirPath, settingsFileName);

        if (File.Exists(appDirPath))
        {
            Debug.WriteLine($"ConfigurationService: loading {settingsFileName} from {appDirPath}");
            return appDirPath;
        }

        Debug.WriteLine($"ConfigurationService: {settingsFileName} not found.");
        return null;
    }
}
