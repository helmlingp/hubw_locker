namespace hubw_locker.Models;

public class LocalSettingsModel
{
    public LocalSettingsOptions LocalSettingsOptions { get; set; } = new();
    public OutOfComplianceOptions OutOfComplianceOptions { get; set; } = new();
    public DeferralLimitOptions DeferralLimitOptions { get; set; } = new();
    public FreezeOptions FreezeOptions { get; set; } = new();
    public OfflineOptions OfflineOptions { get; set; } = new();
}

public class LocalSettingsOptions
{
    public string LogoFile { get; set; } = "logo.png";
    public string LocalSettingsFile { get; set; } = "LocalSettings.json";
    public string RegistryKey { get; set; } = "HKEY_LOCAL_MACHINE\\SOFTWARE\\hubw_locker";
}

public class OutOfComplianceOptions
{
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string DeferButton { get; set; } = string.Empty;
    public string RemediateButton { get; set; } = string.Empty;
    public List<int> DeferDays { get; set; } = new List<int>();
    public int DeferMaxDays { get; set; }
    public List<RemediationTaskConfig> RemediationTasks { get; set; } = new();
}

public class RemediationTaskConfig
{
    public string Name { get; set; } = string.Empty;
    public string Executable { get; set; } = string.Empty;
    public string Argument { get; set; } = string.Empty;
}

public class FreezeOptions
{
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    
    public string UnlockSeed { get; set; } = string.Empty;
    public string UnlockButton { get; set; } = string.Empty;
}

public class DeferralLimitOptions
{
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string RemediateButton{ get; set; } = string.Empty;
}

public class OfflineOptions
{
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int OfflineMaxDays { get; set; } = 14;
}
