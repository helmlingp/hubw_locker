# hubw_locker

**hubw_locker** is a WinUI 3 desktop app for compliance enforcement and guided remediation on Windows devices.

## Contents

- [Overview](#overview)
- [Features](#features)
- [Project Layout](#project-layout)
- [Configuration](#configuration)
- [Configuration Examples](#configuration-examples)
- [Run Modes](#run-modes)
- [Mode Functions](#mode-functions)
- [Build & Run](#build--run)
- [Documentation](#documentation)

## Overview

`hubw_locker` provides three user experiences depending on device state:

- Out-of-compliance (default)
- Offline (`--offline`)
- Lock mode (`--lock`)

It is designed to be policy-driven via JSON configuration and UEM/MDM-delivered overrides.

## Features

- Config-driven UI content and remediation workflows
- Shared remediation execution pipeline across modes
- Device-specific TOTP unlock flow with admin CLI support
- Optional runtime logo override from executable folder
- Scheduler integration for lock/offline enforcement tasks

## Project Structure

```text
hubw_locker/
├── Assets/                      # Images, Lottie JSON, static resources
├── Models/                      # Strongly typed config/workflow models
├── Services/                    # Configuration, remediation, scheduler, unlock services
├── Styles/                      # Shared XAML styles
├── ViewModels/                  # MVVM view models and commands
├── Views/                       # XAML pages and code-behind
├── Tests/                       # Test/support scripts and sample settings
├── LocalSettings.json           # Runtime baseline configuration
├── Templates/                   # Deployment/config templates
├── MainWindow.xaml(.cs)         # App shell and mode routing
└── hubw_locker.csproj           # Build/project metadata
```

## Configuration

Configuration load order (`ConfigurationService.BuildConfiguration()`; last wins):

1. `LocalSettings.json`
2. `compliance_policy.json` in the `hubw_locker.exe` directory (optional override)
3. Environment variables

### Important settings

- `LocalSettingsOptions:LogoFile` – logo file name expected beside `hubw_locker.exe`
- `LocalSettingsOptions:RegistryKey` – registry base path
- `AdminOptions:PinHash` – SHA-256 lowercase hex PIN hash for `--admin`

### Tokenized text

Out-of-compliance:
- `{DeferMaxDays}`
- `{Deferred}`
- `{DeferDaysLeft}`

Offline:
- `{OfflineMaxDays}`

## Configuration Examples

Templates are provided in the repository:

- `Templates/LocalSettings.template.json`
- `Templates/compliance_policy.template.json`

### LocalSettings.json example and options

`LocalSettings.json` is the baseline configuration loaded from the same directory as `hubw_locker.exe`.

```json
{
	"LocalSettingsOptions": {
		"LogoFile": "logo.png",
		"RegistryKey": "HKEY_LOCAL_MACHINE\\Software\\MyApp"
	},
	"AdminOptions": {
		"PinHash": "REPLACE_WITH_SHA256_PIN_HASH"
	},
	"PolicyOptions": {
		"PublicKey": ""
	},
	"OutOfComplianceOptions": {
		"Title": "Out of Compliance",
		"Subtitle": "Your device is non-compliant. Please remediate the issues to regain full functionality.",
		"Description": "You may defer the remediation for up to {DeferMaxDays} days.\nIf you choose to defer, please make sure to remediate the issues before the deferral period expires.\nYou have deferred {Deferred} times and have {DeferDaysLeft} day(s) left.",
		"DeferButtonText": "Defer",
		"RemediateButtonText": "Remediate",
		"DeferDays": [1, 3, 5],
		"DeferMaxDays": 7,
		"RemediationTasks": [
			{ "Label": "Run Windows Update", "Action": "RunWindowsUpdate" },
			{ "Label": "Open Intelligent Hub", "Action": "OpenHubW" },
			{ "Label": "Open Support Portal", "Action": "OpenUrl", "Argument": "https://support.example.com" }
		]
	},
	"DeferralLimitOptions": {
		"Title": "Out of Compliance",
		"Subtitle": "You are past the maximum deferral date of {deferExpired}.",
		"Description": "You must update your device immediately"
	},
	"LockOptions": {
		"Title": "Device Lockdown Mode Enabled",
		"Subtitle": "Your device is currently in lockdown mode",
		"Description": "Please contact your Service Desk for more information.",
		"CertFriendlyName": "REPLACE_WITH_CERT_FRIENDLY_NAME",
		"UnlockSeed": "REPLACE_WITH_FALLBACK_UNLOCK_SEED",
		"UnlockButtonText": "Unlock"
	},
	"OfflineOptions": {
		"Title": "Offline",
		"Subtitle": "Your device has not connected to corporate systems for {OfflineMaxDays} day(s).",
		"Description": "Please disconnect any VPNs and connect to the internet to continue using your device.",
		"OfflineMaxDays": 7,
		"OfflineButtonText": "Remediate",
		"DisconnectVpnButtonText": "Disconnect VPN",
		"RemediationTasks": [
			{ "Label": "Disconnect VPN", "Action": "DisconnectVPN" },
			{ "Label": "Test network connectivity", "Action": "TestNetwork", "Argument": "example.com,microsoft.com,dsXXX.awmdm.com" },
			{ "Label": "Restart device", "Action": "RestartDevice", "Confirm": "This will restart your device in 30 seconds. Are you sure?" }
		]
	},
	"VpnOptions": {
		"Clients": [
			{
				"Name": "Cisco AnyConnect",
				"ExecutableCandidates": [
					"C:\\Program Files (x86)\\Cisco\\Cisco AnyConnect Secure Mobility Client\\vpncli.exe",
					"C:\\Program Files\\Cisco\\Cisco AnyConnect Secure Mobility Client\\vpncli.exe",
					"vpncli.exe"
				],
				"DisconnectArgument": "disconnect",
				"ProcessNames": ["vpnui", "vpncli", "vpnagent", "acvpnagent"],
				"ServiceNames": ["vpnagent", "acvpnagent"]
			},
			{
				"Name": "PaloAlto Global Protect",
				"ExecutableCandidates": [
					"C:\\Program Files\\Palo Alto Networks\\GlobalProtect\\PanGPA.exe",
					"C:\\Program Files\\Palo Alto Networks\\GlobalProtect\\GlobalProtect.exe",
					"PanGPA.exe",
					"GlobalProtect.exe"
				],
				"DisconnectArgument": "disconnect",
				"ProcessNames": ["PanGPA", "PanGPS", "GlobalProtect", "PanGpHip"],
				"ServiceNames": ["PanGPS"]
			}
		]
	}
}
```

Option reference (high level):

- `LocalSettingsOptions`
	- `LogoFile`: file name placed beside `hubw_locker.exe`
	- `RegistryKey`: base registry path used by app services
- `AdminOptions`
	- `PinHash`: SHA-256 lowercase hex of admin PIN
- `OutOfComplianceOptions`
	- UI text, deferral limits, and remediation workflow list
- `DeferralLimitOptions`
	- UI text shown when deferral has expired
- `LockOptions`
	- lock screen text, unlock button text, cert/seed unlock source settings
- `OfflineOptions`
	- offline text, max offline days, remediation workflow list
- `VpnOptions`
	- known VPN clients and process/service disconnect hints

### compliance_policy.json example and options

`compliance_policy.json` is an optional override file loaded from the same directory as `hubw_locker.exe`.
It uses the same key schema as `LocalSettings.json` and typically overrides only sections you need.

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
			{ "Label": "Run Windows Update", "Action": "RunWindowsUpdate" },
			{ "Label": "Open Intelligent Hub", "Action": "OpenHubW" }
		]
	}
}
```

Use this file when you want to adjust out-of-compliance content/workflows without replacing the full `LocalSettings.json`.

This file can also be deployed to devices using a Custom Profile. See [WS1Profile_Deploy_CompliancePolicy.xml](WS1Profile_Deploy_CompliancePolicy.xml).

## Run Modes

- Default: `hubw_locker.exe`
- Lock: `hubw_locker.exe --lock`
- Offline (also configures/updates offline scheduler): `hubw_locker.exe --offline`
- Admin unlock helper: `hubw_locker.exe --admin <device-serial>`

## Mode Functions

### Out-of-compliance mode (default)

- Purpose: guide users through compliance remediation when policy requirements are not met.
- UX: shows title/subtitle/description and remediation tasks from `OutOfComplianceOptions`.
- User actions: defer (if allowed) or remediate.
- Typical trigger: app launched without a command line argument.

### Offline mode (`--offline`)

- Purpose: handle prolonged device offline state. Should be deployed to devices with this option as it will create a scheduled task that runs every 24 hours.
- UX: shows offline messaging and remediation tasks from `OfflineOptions`.
- User actions: run offline remediation workflow (for example VPN disconnect/network checks), then close.
- Typical trigger: launched with `--offline` and device considered offline by policy settings.

### Lock mode (`--lock`)

- Purpose: enforce restricted access until a valid unlock code is entered. Will set a lock mode flag and create a scheduled task that runs on logon.
- UX: full lock screen with device code, countdown, and unlock code input.
- User actions: enter unlock code generated by admin flow.
- Typical trigger: launched with `--lock` or lock mode already enabled.

### Admin helper mode (`--admin <device-serial>`)

- Purpose: service-desk workflow for generating unlock codes for a specific device serial.
- UX: console-mode utility.
- User actions: authenticate with admin PIN and provide unlock code to user.
- Typical trigger: helpdesk/admin execution of `hubw_locker.exe --admin <device-serial>`.

## Build & Run

- Build: `dotnet build`
- Output (typical): `bin/Debug/net10.0-windows10.0.19041.0/win-x64/`

## Documentation

- Changelog: [CHANGELOG.md](CHANGELOG.md)
- Contributing: [CONTRIBUTING.md](CONTRIBUTING.md)
- Deployment: [DEPLOYMENT.md](DEPLOYMENT.md)
- Third-party notices: [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)

## License

see [LICENSE](LICENSE) file

## Author

Created by helmlingp

## Version History

See commit history for changes and updates.
