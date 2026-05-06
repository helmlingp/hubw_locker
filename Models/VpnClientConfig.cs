namespace hubw_locker.Models;

/// <summary>
/// Describes a VPN client that VpnDisconnectService knows how to disconnect.
/// Configured via the VpnOptions:Clients array in LocalSettings.json.
/// </summary>
public sealed class VpnClientConfig
{
    public string Name { get; set; } = string.Empty;
    public string[] ExecutableCandidates { get; set; } = [];
    public string DisconnectArgument { get; set; } = "disconnect";
    public string[] ProcessNames { get; set; } = [];
    public string[] ServiceNames { get; set; } = [];
}
