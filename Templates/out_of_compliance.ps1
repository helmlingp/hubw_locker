# Description: Run hubw_locker in out-of-compliance mode
# Execution Context: User Context with Admin Privileges
# Execution Architecture: EITHER64OR32BIT
# Timeout: 30

# Used to create a compliance_policy.json file for testing Out-of-Compliance scenarios without needing to connect to an MDM or edit the registry directly.
$installDir = "C:\ProgramData\Airwatch\hubw_locker"
$exePath    = Join-Path $installDir "hubw_locker.exe"
$policyPath = Join-Path $installDir "compliance_policy.json"

# Edit the JSON below to customise the Out-of-Compliance experience.
# Keys here override matching keys in LocalSettings.json.
$policyJson = @"
{
  "OutOfComplianceOptions": {
    "Title": "Out of Compliance",
    "Subtitle": "Your device is non-compliant. Please remediate the issues to regain full functionality.",
    "Description": "You may defer the remediation for up to {DeferMaxDays} days.\nIf you choose to defer, please make sure to remediate the issues before the deferral period expires.\nYou have deferred {Deferred} times and have {DeferDaysLeft} day(s) left.",
    "DeferButtonText": "Defer",
    "RemediateButtonText": "Remediate",
    "DeferDays": [1, 3, 5],
    "DeferMaxDays": 7,
    "RemediationTasks": [
      {
        "Label": "Run Windows Update",
        "Action": "RunWindowsUpdate"
      },
      {
        "Label": "Open Intelligent Hub",
        "Action": "OpenHubW"
      }
    ]
  }
}
"@

# Deploy compliance_policy.json
Set-Content -Path $policyPath -Value $policyJson -Encoding UTF8 -Force
Write-Output "Wrote compliance policy to: $policyPath"

# Launch hubw_locker.exe in the active user session (Hub runs as SYSTEM)
if (-not (Test-Path $exePath)) {
    Write-Error "hubw_locker.exe not found at: $exePath"
    exit 2
} else {
  Start-Process -FilePath $exePath -ArgumentList "--compliance" -WorkingDirectory $installDir
  Write-Output "Launched hubw_locker.exe --compliance"
}