using Microsoft.Extensions.Configuration;

namespace hubw_locker.Services;

public static class LogoService
{
    public static Uri? TryGetOverrideLogoUri()
    {
        IConfiguration config = ConfigurationService.BuildConfiguration();
        var logoFile = config["LocalSettingsOptions:LogoFile"];

        if (string.IsNullOrWhiteSpace(logoFile))
            return null;

        var fileNameOnly = Path.GetFileName(logoFile.Trim());
        if (string.IsNullOrWhiteSpace(fileNameOnly))
            return null;

        var appDirPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileNameOnly);
        if (!File.Exists(appDirPath))
            return null;

        return new Uri(appDirPath, UriKind.Absolute);
    }
}
