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

## MDM/UEM deployment

Recommended approach:

1. Deploy app binaries to target path (for example: `C:\ProgramData\Airwatch\hubw_locker`).
2. Deploy policy file(s) as required to override base settings in `LocalSettings.json` (optional):
   - `compliance_policy.json` alongside `hubw_locker.exe`
3. Launch as needed with startup arguments:
   - Offline mode (default): no args
   - Out-of-compliance mode: `--compliance`
   - Lock mode: `--lock`

All runtime configuration files should be deployed relative to `hubw_locker.exe`.

## Default Mode

When launched with no mode arguments, `hubw_locker.exe` runs the offline flow.

What it does:
- Reads `OfflineOptions:OfflineMaxDays` from configuration (default `14` if not set).
- Ensures/updates the offline interval scheduled task.
- Checks offline state before showing UI.
- Exits immediately if the device is not considered offline.

Deployment note:
- Use default mode for background/recurring enforcement scenarios where the app should only present UI when offline criteria are met.

## Out-of-Compliance Mode

Out-of-compliance mode is now explicit and is triggered with:
- `hubw_locker.exe --compliance`

What it does:
- Loads `OutOfComplianceOptions` UI text and remediation tasks.
- Supports deferral logic/token replacement (`{DeferMaxDays}`, `{Deferred}`, `{DeferDaysLeft}`).
- Runs configured remediation actions and updates task status/progress.

Deployment note:
- Use `--compliance` for interactive remediation campaigns where you want to provide a specific set of workflow items to execute for a specific compliance scenario. This can be paired with Workspace ONE UEM compliance policies and executed by a UEM Script in User Context.

## Lock mode dependencies

Lock mode relies on `LockOptions` in `LocalSettings.json` for UI text.

For unlock-code seed derivation:
- preferred: certificate via `LockOptions:CertFriendlyName`
- fallback: `LockOptions:UnlockSeed`

## Optional branding override

Set `LocalSettingsOptions:LogoFile` and place the file beside `hubw_locker.exe`.
If missing, app falls back to packaged `Assets/logo.png`.

## Admin PIN

Admin mode (`--admin`) checks `AdminOptions:PinHash` in `LocalSettings.json`.
Store SHA-256 lowercase hex hash, not plaintext PIN.

## Versioning

Current project version is set in:
- `hubw_locker.csproj` (`Version`, `FileVersion`)

## Post-deploy validation checklist

- App launches in expected mode(s)
- Expected config values are visible in UI
- Remediation actions execute correctly
- Lock page text/branding are correct
- Admin mode requires PIN when configured
