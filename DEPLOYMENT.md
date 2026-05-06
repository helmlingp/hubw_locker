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

1. Deploy app binaries to target path (for example: `C:\Program Files\hubw_locker`).
2. Deploy policy file(s):
   - optional `compliance_policy.json` alongside `hubw_locker.exe`
3. Launch as needed with startup arguments:
   - default: no args
   - lock mode: `--lock`
   - offline mode: `--offline`

All runtime configuration files should be deployed relative to `hubw_locker.exe`.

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
