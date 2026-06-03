# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

---

## [0.3.0] - 2026-06-03

### Added
- GUI admin unlock workflow for `--admin`:
  - serial number input
  - admin PIN input
  - Generate Code action
  - live countdown refresh for current/next TOTP windows
- New admin page UX aligned with existing app visual style.

### Changed
- Admin helper mode (`--admin`) now launches in-app GUI instead of console output.
- Out-of-compliance trigger script now launches explicitly with `--compliance`.
- Documentation updated to include script-based launch guidance for lock and out-of-compliance flows.

## [0.2.0] - 2026-05-06

### Added
- Project documentation set:
  - README
  - CONTRIBUTING
  - DEPLOYMENT
  - CHANGELOG
- Third-party notices document:
  - THIRD_PARTY_NOTICES
- Logo override support from `LocalSettingsOptions:LogoFile` when file exists beside `hubw_locker.exe`.
- Shared remediation helpers/services:
  - `RemediationWorkflowService`
  - `RemediationTaskStatus`
  - `ProcessService`
- New explicit out-of-compliance launch argument:
  - `--compliance`

### Changed
- Lock page layout updated:
  - centered and enlarged animated visual
  - text moved below animation and centered
  - larger lock text styling
  - device code section centered and simplified
  - unlock input/button centered
- Lock page text now explicitly sourced from `LockOptions` in `LocalSettings.json`.
- Token replacement made robust (case/spacing tolerant):
  - Out-of-compliance: `{DeferMaxDays}`, `{Deferred}`, `{DeferDaysLeft}`
  - Offline: `{OfflineMaxDays}`
- Configuration and policy handling simplified to focus on unsigned `compliance_policy.json` and `policy.json` layers.
- Mode routing updated:
  - default/no-arg flow now runs offline path
  - out-of-compliance flow now runs via `--compliance`
- Offline run mode and scheduling behavior updated:
  - offline interval task now launches with no parameter
  - default/offline flow ensures scheduler alignment on launch
- Out-of-compliance UX behavior updated:
  - defer button is hidden after remediation tasks complete successfully
- Documentation expanded with operational guidance:
  - mode precedence matrix
  - scheduler behavior details
  - TOTP flow, requirements, troubleshooting, and certificate lifecycle guidance
  - security hardening and day-0/day-2 validation checklists
  - add compliance_policy.json example to deployment guide
  - update admin PIN hash PowerShell example for broader PowerShell/.NET compatibility
  - document exact lock-screen identifier requirement for --admin unlock flow
- Build update
  - enable reliable single-exe publish with self-extract settings
  - disable release trimming to prevent published runtime page-load issues
  - clean minor service usings and add test local settings sample

### Removed
- Signed `compliance-policy.json` loading path.
- `PolicySignatureService` active usage.
- Legacy alternate policy source/model active usage.
- `--enableofflinemode` command-line path.

## [0.1.1] - Previous

### Notes
- Initial documented baseline before the 0.2.0 documentation and refactor pass.
