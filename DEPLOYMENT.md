# Deployment Guide

This document covers packaging and policy/config deployment for `hubw_locker`.

## Build artifacts

Build with:
- `dotnet build`

Typical output path:
- `bin/Debug/net10.0-windows10.0.19041.0/win-x64/`

Key files:
- `hubw_locker.exe`
- `LocalSettings.json`
- app runtime dependencies

## Configuration files

Runtime config layers (last wins):
1. `LocalSettings.json` (base)
2. `compliance_policy.json` in the `hubw_locker.exe` directory (optional override)
3. environment variables

### Example `compliance_policy.json`

Use `compliance_policy.json` for partial overrides only (you do not need to repeat the full `LocalSettings.json`).

Example:

```json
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
```

Deployment location:
- Place this file beside `hubw_locker.exe` as `compliance_policy.json`.
- Any keys omitted from this file continue to use values from `LocalSettings.json`.

## MDM/UEM deployment

Recommended approach:

1. Deploy app binaries to target path (for example: `C:\ProgramData\Airwatch\hubw_locker`).
2. Deploy policy file(s) as required to override base settings in `LocalSettings.json` (optional):
   - `compliance_policy.json` alongside `hubw_locker.exe`
3. Launch as needed with startup arguments:
   - Offline mode (default): no args
   - Out-of-compliance mode: `--compliance`
   - Lock mode: `--lock`

Template launch scripts available in this repository:
- `Templates/lock_device.ps1` → launches `hubw_locker.exe --lock`
- `Templates/out_of_compliance.ps1` → writes `compliance_policy.json` example and launches `hubw_locker.exe --compliance`

All runtime configuration files should be deployed relative to `hubw_locker.exe`.

## Mode precedence and launch matrix

Mode evaluation order:

1. `--lock` (or persisted lock-state)
2. `--compliance`
3. default offline flow

Examples:

- `hubw_locker.exe --lock --compliance` → Lock mode
- `hubw_locker.exe --compliance` → Out-of-compliance mode
- `hubw_locker.exe` → Offline mode flow
- `hubw_locker.exe --offline` → same effective behavior as default offline flow

## Default Mode

When launched with no mode arguments, `hubw_locker.exe` runs the offline flow.

What it does:
- Reads `OfflineOptions:OfflineMaxDays` from configuration (default `14` if not set).
- Ensures/updates the offline interval scheduled task.
- Checks offline state before showing UI.
- Exits immediately if the device is not considered offline.

Deployment note:
- Use default mode for background/recurring enforcement scenarios where the app should only present UI when offline criteria are met.

### Offline scheduler behavior details

- Task name: `hubw_locker - Offline Interval`
- Action: runs `hubw_locker.exe --offline`
- Frequency source: `OfflineOptions:OfflineMaxDays` × 24 hours
- Update behavior: task is recreated/updated to stay aligned with current config
- Run context: interactive token, highest run level
- If offline check fails at runtime, process exits without opening offline UI

## Out-of-Compliance Mode

Out-of-compliance mode is now explicit and is triggered with:
- `hubw_locker.exe --compliance`

What it does:
- Loads `OutOfComplianceOptions` UI text and remediation tasks.
- Supports deferral logic/token replacement (`{DeferMaxDays}`, `{Deferred}`, `{DeferDaysLeft}`).
- Runs configured remediation actions and updates task status/progress.

Deployment note:
- Use `--compliance` for interactive remediation campaigns where you want to provide a specific set of workflow items to execute for a specific compliance scenario. This can be paired with Workspace ONE UEM compliance policies and executed by a UEM Script in User Context.
- Reference script template: `Templates/out_of_compliance.ps1`.

## Lock mode dependencies

Lock mode relies on `LockOptions` in `LocalSettings.json` for UI text. 

For unlock-code seed derivation:
- preferred: certificate via `LockOptions:CertFriendlyName`
- fallback: `LockOptions:UnlockSeed`

### TOTP unlock flow (lock mode)

1. Device enters lock mode (`--lock`), shows lock UI, and expects a 6-digit unlock code.
2. Device derives a per-device seed from:
    - master secret (preferred: certificate `RawData`, fallback: `UnlockSeed`)
    - device serial (`Win32_BIOS.SerialNumber`, fallback: machine name)
3. Unlock code validation uses RFC 6238 TOTP with a 1-hour step and ±1 window drift tolerance.
4. On valid code, lock can be cleared; on invalid codes, brute-force controls apply.

### Lock mode requirements

- Consistent secret material on both sides (device + admin workflow):
   - same certificate bytes or same fallback seed
- Stable device serial visibility (WMI access to `Win32_BIOS` recommended)
- Accurate UTC/system time (TOTP time window dependent)

### Lock mode recommendations

- Prefer certificate-based secret source over plaintext seed fallback.
- Deploy the public certificate to endpoints via UEM/MDM and keep naming aligned with `LockOptions:CertFriendlyName`.
- Treat `UnlockSeed` as emergency fallback only; rotate if exposure is suspected.
- Include a helpdesk runbook for serial lookup, expected code window behavior, and lockout recovery timing.

### Certificate lifecycle and rotation

Recommended rotation pattern:

1. Generate and approve new certificate material.
2. Deploy new public cert to endpoints/admin workstations.
3. Update `LockOptions:CertFriendlyName` in deployment `LocalSettings.json`.
4. Roll out in phases (pilot → ringed deployment → full fleet).
5. Validate unlock success against representative devices before revoking old cert.

Rollback guidance:

- Keep prior cert available during cutover.
- Revert `CertFriendlyName` via config rollout if unlock failures exceed threshold.
- Preserve a tested emergency `UnlockSeed` fallback process for incident response.

## Admin PIN

Admin mode (`--admin`) checks `AdminOptions:PinHash` in `LocalSettings.json`.
Store SHA-256 lowercase hex hash, not plaintext PIN.
Admin mode now runs as an in-app GUI flow.

### How the PIN hash is created

`AdminOptions:PinHash` must be the lowercase hex output of:
- `SHA-256(UTF-8(PIN))`

Example (`123456` shown only for illustration):
- input PIN: `123456`
- output hash format: `8d969eef6ecad3c29a3a629280e686cf...` (64 hex chars)

### Process: create and embed `PinHash` into deployment `LocalSettings.json`

Use this process in your release pipeline (or controlled pre-deploy step):

1. Copy `Templates/LocalSettings.template.json` to a deployment `LocalSettings.json` working file.
2. Generate SHA-256 lowercase hex from the chosen admin PIN.
3. Set `AdminOptions:PinHash` in the deployment `LocalSettings.json`.
4. Validate the value is exactly 64 lowercase hex characters.
5. Deploy that `LocalSettings.json` with `hubw_locker.exe` to endpoints.

PowerShell reference (manual generation):

```powershell
$pin = Read-Host "Enter admin PIN" -AsSecureString
$plainPin = [System.Runtime.InteropServices.Marshal]::PtrToStringAuto(
    [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($pin))
$pinHashBytes = [System.Security.Cryptography.SHA256]::Create().ComputeHash(
    [System.Text.Encoding]::UTF8.GetBytes($plainPin))
$pinHash = [System.BitConverter]::ToString($pinHashBytes).Replace('-','').ToLower()
$plainPin = $null
$pinHash
```

Then write the value into `LocalSettings.json`:

```json
"AdminOptions": {
   "PinHash": "<64-char-lowercase-sha256>"
}
```

### Process when a certificate is used (recommended)

If you use certificate-based TOTP secret derivation (recommended), add this to your deployment process:

1. Choose a certificate friendly name (for example `hubw_locker_compliance`).
2. Set `LockOptions:CertFriendlyName` in deployment `LocalSettings.json` to that exact value.
3. Deploy the **same public certificate** to endpoints (certificate store preferred) and admin environment.
4. Ensure `hubw_locker` can resolve that cert by friendly name on endpoints:
   - `LocalMachine\My` (preferred for managed device scope), or
   - `CurrentUser\My` (user-context deployment).
5. Ensure admin unlock generation resolves the same cert bytes:
   - from cert store, or
   - from `{CertFriendlyName}.pem` beside `hubw_locker.exe` on the admin workstation.
6. Validate with a test device: lock device, run `--admin <device-serial>`, and confirm unlock succeeds.

`LocalSettings.json` example for certificate mode:

```json
"LockOptions": {
   "CertFriendlyName": "hubw_locker_compliance",
   "UnlockSeed": "REPLACE_WITH_FALLBACK_UNLOCK_SEED"
}
```

Notes:
- The app uses certificate `RawData` (public cert bytes) as the master secret source when cert lookup succeeds.
- Keep `UnlockSeed` as emergency fallback only; certificate source takes precedence.
- The certificate private key is not required by `hubw_locker` for TOTP derivation.

### Automation option in this repository

`Tests/New-TestKeys.ps1` already includes an interactive admin PIN step that:
- prompts for PIN + confirmation
- computes SHA-256 lowercase hex from the PIN and certificate with the configured certificate friendly name
- writes `AdminOptions:PinHash` into `LocalSettings.json`

This is useful for test/lab workflows; for production, run an equivalent controlled process in your secure build/release pipeline.

### TOTP flow in admin mode

- Service desk runs `hubw_locker.exe --admin <device-serial>`.
- The `<device-serial>` value must match the identifier shown on the lock screen exactly (character-for-character).
- If BIOS serial lookup is unavailable/invalid, the app falls back to machine name; in that case, use the displayed machine name with `--admin` argument.
- Admin authenticates with PIN in the GUI (validated against `AdminOptions:PinHash`).
- Tool derives the same per-device seed and generates current/adjacent 6-digit TOTP codes with live validity countdown.
- That code is provided to the user on the locked device.

### Admin mode requirements

- `AdminOptions:PinHash` must be present and managed securely.
- Admin environment must use the same master secret source strategy as endpoints (certificate or approved fallback).
- Correct target serial must be used, otherwise generated codes will not unlock the device.

### Admin mode recommendations

- Require strong PIN policy and controlled distribution to authorized support staff only.
- Keep admin workstation time synchronized (NTP) to avoid time-window mismatches.
- Prefer certificate-based master secret handling on admin systems; avoid embedding reusable plaintext seeds.
- Rotate admin PIN and secret material on a defined schedule and after personnel/process changes.
- Never commit plaintext PINs or ad-hoc PIN notes to source control, tickets, or deployment scripts.

## TOTP troubleshooting runbook

Common issues:

- Code always rejected on device:
   - verify the identifier used by admin flow exactly matches the value shown on the lock screen (serial or machine-name fallback)
   - verify cert/fallback seed source is identical between admin and endpoint
   - verify endpoint/admin clocks are synchronized
- Works on some devices only:
   - check cert deployment scope/store placement (`LocalMachine\My` vs `CurrentUser\My`)
   - verify `LockOptions:CertFriendlyName` consistency across rings
- Repeated lockout behavior:
   - account for failed-attempt throttling window before retrying
   - confirm operators are using current code window

## Security hardening checklist

- Enforce strong admin PIN policy and periodic rotation.
- Restrict access to admin unlock workflow to authorized support roles.
- Prefer certificate-based secret source; treat `UnlockSeed` as emergency fallback only.
- Store cert/private-key artifacts in approved secret-management systems.
- Maintain audit trail for lock/unlock operations and admin unlock usage.
- Keep endpoint/admin systems time-synchronized via enterprise NTP.

## Operational validation (day-0 / day-2)

Day-0 (initial deployment):

- Verify all target launch modes on pilot devices.
- Verify offline task creation and interval correctness.
- Verify lock/unlock end-to-end using admin flow and real serial.
- Verify out-of-compliance remediation task execution and status updates.

Day-2 (steady state):

- Confirm scheduler remains aligned after config updates.
- Confirm expected lock/offline frequency and user experience.
- Spot-check admin PIN enforcement and unlock success across device models.
- Review support incidents for time skew/serial mismatch patterns.

## Config schema compatibility notes

- `compliance_policy.json` is a partial override layer; absent keys fall back to `LocalSettings.json`.
- Rebase deployment configs from templates on each release, then apply environment-specific overrides.
- Validate required sections before rollout:
   - `AdminOptions`
   - `LockOptions`
   - `OfflineOptions`
   - `OutOfComplianceOptions`

## Optional branding override

Set `LocalSettingsOptions:LogoFile` and place the file beside `hubw_locker.exe`.
If missing, app falls back to packaged `Assets/logo.png`.

## Versioning

Current project version is set in:
- `hubw_locker.csproj` (`Version`, `FileVersion`)

## Post-deploy validation checklist

- App launches in expected mode(s)
- Expected config values are visible in UI
- Remediation actions execute correctly
- Lock page text/branding are correct
- Admin mode requires PIN when configured
