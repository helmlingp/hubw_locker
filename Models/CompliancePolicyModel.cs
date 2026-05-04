using System.Text.Json.Serialization;

namespace hubw_locker.Models;

/// <summary>
/// Typed model for the compliance-policy.json pushed by UEM Custom Profile.
/// Fields map to LocalSettings keys via CompliancePolicyConfigurationSource.
/// </summary>
public class CompliancePolicyModel
{
    [JsonPropertyName("policyVersion")]
    public int PolicyVersion { get; set; }

    /// <summary>LOCKED | OUT_OF_COMPLIANCE | OFFLINE</summary>
    [JsonPropertyName("state")]
    public string State { get; set; } = string.Empty;

    [JsonPropertyName("headline")]
    public string Headline { get; set; } = string.Empty;

    [JsonPropertyName("subhead")]
    public string Subhead { get; set; } = string.Empty;

    [JsonPropertyName("body")]
    public string Body { get; set; } = string.Empty;

    [JsonPropertyName("workflows")]
    public List<WorkflowConfig> Workflows { get; set; } = [];

    /// <summary>
    /// Base64-encoded DER ECDSA-P256 signature over the canonical JSON
    /// (all fields except "signature" itself, keys sorted, no whitespace).
    /// Set to empty string to disable verification during development.
    /// </summary>
    [JsonPropertyName("signature")]
    public string Signature { get; set; } = string.Empty;
}

public class WorkflowConfig
{
    [JsonPropertyName("label")]
    public string Label { get; set; } = string.Empty;

    /// <summary>HubSync | RestartService | RunPowerShell | OpenUrl | RunExecutable</summary>
    [JsonPropertyName("action")]
    public string Action { get; set; } = string.Empty;

    [JsonPropertyName("argument")]
    public string Argument { get; set; } = string.Empty;

    /// <summary>Confirmation prompt shown before running. Empty means no confirmation needed.</summary>
    [JsonPropertyName("confirm")]
    public string Confirm { get; set; } = string.Empty;
}
