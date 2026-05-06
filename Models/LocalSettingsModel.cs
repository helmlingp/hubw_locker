namespace hubw_locker.Models;

public class LocalSettingsModel
{
    public LocalSettingsOptions LocalSettingsOptions { get; set; } = new();
    public AdminOptions AdminOptions { get; set; } = new();
    public OutOfComplianceOptions OutOfComplianceOptions { get; set; } = new();
    public DeferralLimitOptions DeferralLimitOptions { get; set; } = new();
    public LockOptions LockOptions { get; set; } = new();
    public OfflineOptions OfflineOptions { get; set; } = new();
    public PolicyOptions PolicyOptions { get; set; } = new();
    public VpnOptions VpnOptions { get; set; } = new();
}

public class LocalSettingsOptions
{
    public string LogoFile { get; set; } = "logo.png";
    public string LocalSettingsFile { get; set; } = "LocalSettings.json";
    public string RegistryKey { get; set; } = "HKEY_LOCAL_MACHINE\\SOFTWARE\\hubw_locker";
}

public class AdminOptions
{
    /// <summary>
    /// SHA-256 hex hash of the admin PIN required to use the --admin tool.
    /// Generate with: SHA256(UTF-8(pin)) as lowercase hex.
    /// Use New-TestKeys.ps1 to set this automatically.
    /// Leave empty to disable PIN protection (not recommended for production).
    /// </summary>
    public string PinHash { get; set; } = string.Empty;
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
    /// <summary>Display name (used when Label is absent).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Display name from policy workflows. Falls back to Name.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>
    /// Workflow action type: HubSync | RestartService | RunPowerShell | OpenUrl | RunExecutable.
    /// When empty, falls back to legacy Executable/Argument execution.
    /// </summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>Legacy: path to executable. Used when Action is empty or RunExecutable.</summary>
    public string Executable { get; set; } = string.Empty;

    /// <summary>Service name, script path, URL, or command argument depending on Action.</summary>
    public string Argument { get; set; } = string.Empty;

    /// <summary>Confirmation prompt shown before execution. Empty = no confirmation required.</summary>
    public string Confirm { get; set; } = string.Empty;

    public string DisplayName => !string.IsNullOrWhiteSpace(Label) ? Label : Name;
}

public class LockOptions
{
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string UnlockButtonText { get; set; } = string.Empty;

    /// <summary>Cert store friendly name for the master secret. Default: hubw_locker_compliance.</summary>
    public string CertFriendlyName { get; set; } = string.Empty;

    /// <summary>Fallback master secret when no cert is available.</summary>
    public string UnlockSeed { get; set; } = string.Empty;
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
    public List<RemediationTaskConfig> RemediationTasks { get; set; } = new();
}

public class VpnOptions
{
    public List<VpnClientConfig> Clients { get; set; } = new();
}

public class PolicyOptions
{
    /// <summary>
    /// Reserved for future policy metadata.
    /// </summary>
    public string PublicKey { get; set; } = string.Empty;
}
