using System.Diagnostics;
using System.Text.Json;
using hubw_locker.Models;
using Microsoft.Extensions.Configuration;

namespace hubw_locker.Services;

/// <summary>
/// Reads compliance-policy.json (UEM Custom Profile format), verifies its signature,
/// and maps its fields into the standard LocalSettings key paths so ViewModels need
/// no changes.
///
/// Field mapping:
///   headline  → {StatePrefix}:Title
///   subhead   → {StatePrefix}:Subtitle
///   body      → {StatePrefix}:Description
///   workflows → OutOfComplianceOptions:RemediationTasks:{n}:{field}
///
/// StatePrefix is derived from the policy's "state" field:
///   LOCKED           → FreezeOptions
///   OFFLINE          → OfflineOptions
///   OUT_OF_COMPLIANCE / (default) → OutOfComplianceOptions
/// </summary>
public class CompliancePolicyConfigurationSource : IConfigurationSource
{
    private readonly string _filePath;

    public CompliancePolicyConfigurationSource(string filePath) => _filePath = filePath;

    public IConfigurationProvider Build(IConfigurationBuilder builder) =>
        new CompliancePolicyConfigurationProvider(_filePath);
}

public class CompliancePolicyConfigurationProvider : ConfigurationProvider
{
    private readonly string _filePath;

    public CompliancePolicyConfigurationProvider(string filePath) => _filePath = filePath;

    public override void Load()
    {
        if (!File.Exists(_filePath))
            return;

        string rawJson;
        try
        {
            rawJson = File.ReadAllText(_filePath);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"CompliancePolicyConfigurationProvider: cannot read {_filePath} — {ex.Message}");
            return;
        }

        CompliancePolicyModel? policy;
        try
        {
            policy = JsonSerializer.Deserialize<CompliancePolicyModel>(rawJson,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (JsonException ex)
        {
            Debug.WriteLine($"CompliancePolicyConfigurationProvider: JSON parse error — {ex.Message}");
            return;
        }

        if (policy is null)
            return;

        if (!PolicySignatureService.Verify(rawJson, policy.Signature))
        {
            Debug.WriteLine("CompliancePolicyConfigurationProvider: invalid signature — policy not applied.");
            return;
        }

        var prefix = StateToPrefix(policy.State);

        if (!string.IsNullOrWhiteSpace(policy.Headline))
            Data[$"{prefix}:Title"] = policy.Headline;

        if (!string.IsNullOrWhiteSpace(policy.Subhead))
            Data[$"{prefix}:Subtitle"] = policy.Subhead;

        if (!string.IsNullOrWhiteSpace(policy.Body))
            Data[$"{prefix}:Description"] = policy.Body;

        for (var i = 0; i < policy.Workflows.Count; i++)
        {
            var wf = policy.Workflows[i];
            var key = $"OutOfComplianceOptions:RemediationTasks:{i}";
            Data[$"{key}:Label"] = wf.Label;
            Data[$"{key}:Action"] = wf.Action;
            Data[$"{key}:Argument"] = wf.Argument;
            Data[$"{key}:Confirm"] = wf.Confirm;
            // Keep Name in sync for backward compat with any code still reading :Name
            Data[$"{key}:Name"] = wf.Label;
        }

        Debug.WriteLine($"CompliancePolicyConfigurationProvider: applied policy v{policy.PolicyVersion} (state={policy.State}).");
    }

    private static string StateToPrefix(string state) =>
        state.ToUpperInvariant() switch
        {
            "LOCKED" => "FreezeOptions",
            "OFFLINE" => "OfflineOptions",
            _ => "OutOfComplianceOptions"
        };
}
