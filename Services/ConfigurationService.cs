using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Extensions.Configuration;

namespace hubw_locker.Services;

public class ConfigurationService
{
    private static IConfiguration? _configuration;

    public static IConfiguration BuildConfiguration(bool reload = false)
    {
        if (!reload && _configuration is not null)
        {
            return _configuration;
        }

        var settingsFilePath = EnsureSettingsFileExists("LocalSettings.json");
        var builder = new ConfigurationBuilder();

        if (settingsFilePath is not null)
        {
            builder.AddJsonFile(settingsFilePath, optional: false, reloadOnChange: true);
        }

        builder.AddEnvironmentVariables();

        _configuration = builder.Build();
        return _configuration;
    }

    private static string? EnsureSettingsFileExists(string settingsFileName)
    {
        // Get current working directory and application directory
        var currentDir = Directory.GetCurrentDirectory();
        var appDir = AppDomain.CurrentDomain.BaseDirectory;
        
        var currentDirSettingsPath = Path.Combine(currentDir, settingsFileName);
        var appDirSettingsPath = Path.Combine(appDir, settingsFileName);

        // Check if LocalSettings.json exists in current directory
        if (!File.Exists(currentDirSettingsPath) && File.Exists(appDirSettingsPath))
        {
            try
            {
                // Export/copy LocalSettings.json from app directory to current directory
                File.Copy(appDirSettingsPath, currentDirSettingsPath, overwrite: false);
                Debug.WriteLine($"Exported {settingsFileName} to: {currentDirSettingsPath}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to export {settingsFileName}: {ex.Message}");
            }
        }

        if (File.Exists(currentDirSettingsPath))
        {
            Debug.WriteLine($"Loading {settingsFileName} from: {currentDirSettingsPath}");
            return currentDirSettingsPath;
        }

        if (File.Exists(appDirSettingsPath))
        {
            Debug.WriteLine($"Loading {settingsFileName} from: {appDirSettingsPath}");
            return appDirSettingsPath;
        }

        Debug.WriteLine($"{settingsFileName} not found in current or app directory.");
        return null;
    }
}
