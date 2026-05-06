# New-TestKeys.ps1
#
# Generates a throwaway RSA-2048 keypair for compliance-lock testing.
#
# Security model:
#   - DEVICES receive only the PUBLIC certificate (no private key).
#     MasterSecretService uses cert.RawData (public DER bytes) as the TOTP
#     master secret. Devices never hold private key material.
#   - ADMIN WORKSTATIONS hold the certificate PEM (same public bytes) next to
#     hubw_locker.exe. MasterSecretService loads the cert PEM to derive the
#     same per-device TOTP seeds as the locked device.
#   - The PFX (cert + private key) is for distributing the cert to additional
#     admin workstations. The private key itself is NOT used by hubw_locker
#     for TOTP — only cert.RawData matters.
#   - Per-device codes: seed = HMAC-SHA256(cert.RawData, serial).
#     A code for serial A cannot unlock serial B.
#
# DO NOT use these keys for anything other than local VM testing - the
# real production cert is deployed via UEM/MDM and never leaves IT.
#
# Usage:
#   .\New-TestKeys.ps1                       # writes to .\keys
#   .\New-TestKeys.ps1 -OutDir C:\keys-test  # custom location

param(
    [string] $OutDir = (Join-Path $PSScriptRoot 'keys')
)

$ErrorActionPreference = 'Stop'

$FriendlyName = 'hubw_locker_compliance'

if (-not (Test-Path $OutDir)) {
    New-Item -ItemType Directory -Path $OutDir | Out-Null
}

$rsa = [System.Security.Cryptography.RSA]::Create(2048)


# Build a self-signed certificate backed by the RSA key
$certReq = [System.Security.Cryptography.X509Certificates.CertificateRequest]::new(
    "CN=$FriendlyName",
    $rsa,
    [System.Security.Cryptography.HashAlgorithmName]::SHA256,
    [System.Security.Cryptography.RSASignaturePadding]::Pkcs1
)
$cert = $certReq.CreateSelfSigned(
    [System.DateTimeOffset]::UtcNow.AddMinutes(-5),
    [System.DateTimeOffset]::UtcNow.AddYears(10)
)
$cert.FriendlyName = $FriendlyName

# ── Device cert store: install PUBLIC ONLY (no private key) ─────────────────
# MasterSecretService uses cert.RawData from the store — private key not needed.
$publicCert = [System.Security.Cryptography.X509Certificates.X509Certificate2]::new($cert.RawData)
$publicCert.FriendlyName = $FriendlyName

$store = [System.Security.Cryptography.X509Certificates.X509Store]::new(
    [System.Security.Cryptography.X509Certificates.StoreName]::My,
    [System.Security.Cryptography.X509Certificates.StoreLocation]::CurrentUser
)
$store.Open([System.Security.Cryptography.X509Certificates.OpenFlags]::ReadWrite)
$existing = $store.Certificates | Where-Object { $_.FriendlyName -eq $FriendlyName }
foreach ($old in $existing) {
    $store.Remove($old)
    Write-Host "  Removed existing cert: $($old.Thumbprint)" -ForegroundColor DarkYellow
}
$store.Add($publicCert)
$store.Close()

# ── Admin tool: cert PEM (public bytes) ─────────────────────────────────────
# MasterSecretService.TryLoadFromPemFile looks for "{FriendlyName}.pem".
# Drop this file next to hubw_locker.exe on admin workstations that don't
# have the cert installed in their store.
$certPemPath = Join-Path $OutDir "$FriendlyName.pem"
$certPem = "-----BEGIN CERTIFICATE-----`n" +
    [System.Convert]::ToBase64String($cert.RawData, [System.Base64FormattingOptions]::InsertLineBreaks) +
    "`n-----END CERTIFICATE-----"
[System.IO.File]::WriteAllText($certPemPath, $certPem)

# ── Admin distribution: PFX (cert + private key) ────────────────────────────
# Import this on admin workstations to install the cert in their store.
# The private key is retained here for future cert re-issuance only.
$pfxPath = Join-Path $OutDir "$FriendlyName.pfx"
$pfxBytes = $cert.Export([System.Security.Cryptography.X509Certificates.X509ContentType]::Pfx)
[System.IO.File]::WriteAllBytes($pfxPath, $pfxBytes)

# ── Admin PIN ────────────────────────────────────────────────────────────────
# Prompt for a PIN, hash it with SHA-256, and write it into LocalSettings.json
# under AdminOptions:PinHash. The admin must enter this PIN each time they run
# hubw_locker.exe --admin to access unlock codes.
Write-Host ""
Write-Host "Set admin PIN" -ForegroundColor Cyan
Write-Host "  This PIN will be required each time --admin is used to generate an unlock code."

$localSettingsPath = Join-Path $PSScriptRoot '..\LocalSettings.json'
$pin1 = $null
$pin2 = $null

do {
    $secPin1 = Read-Host "  Enter admin PIN" -AsSecureString
    $secPin2 = Read-Host "  Confirm admin PIN" -AsSecureString
    $pin1 = [System.Runtime.InteropServices.Marshal]::PtrToStringAuto(
                [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($secPin1))
    $pin2 = [System.Runtime.InteropServices.Marshal]::PtrToStringAuto(
                [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($secPin2))
    if ($pin1 -ne $pin2) {
        Write-Host "  PINs do not match. Try again." -ForegroundColor Red
    }
} while ($pin1 -ne $pin2)

$pinHashBytes = [System.Security.Cryptography.SHA256]::Create().ComputeHash(
    [System.Text.Encoding]::UTF8.GetBytes($pin1))
$pinHash = [System.BitConverter]::ToString($pinHashBytes).Replace('-','').ToLower()
$pin1 = $null; $pin2 = $null  # clear plaintext from memory

# Patch AdminOptions:PinHash in LocalSettings.json
if (Test-Path $localSettingsPath) {
    $json = Get-Content $localSettingsPath -Raw | ConvertFrom-Json
    if (-not $json.PSObject.Properties['AdminOptions']) {
        $json | Add-Member -NotePropertyName 'AdminOptions' -NotePropertyValue ([PSCustomObject]@{ PinHash = $pinHash })
    } else {
        $json.AdminOptions.PinHash = $pinHash
    }
    $json | ConvertTo-Json -Depth 10 | Set-Content $localSettingsPath -Encoding UTF8
    Write-Host "  Admin PIN hash written to: $localSettingsPath" -ForegroundColor Green
} else {
    Write-Host "  LocalSettings.json not found at $localSettingsPath" -ForegroundColor Red
    Write-Host "  Set AdminOptions:PinHash manually to: $pinHash" -ForegroundColor Yellow
}

Write-Host ""
Write-Host "Test cert created:" -ForegroundColor Green
Write-Host "  Certificate PEM : $certPemPath"
Write-Host "    -> Copy next to hubw_locker.exe on ADMIN workstations"
Write-Host "    -> hubw_locker.exe --admin will use this to derive per-device codes"
Write-Host "  PFX (cert+key)  : $pfxPath  (no password - test use only)"
Write-Host "    -> Import on admin workstations as an alternative to the cert PEM"
Write-Host "  Raw private key : $rawPrivPath  (archive only - NOT used by hubw_locker)"
Write-Host ""
Write-Host "PUBLIC certificate installed on THIS machine (no private key):" -ForegroundColor Green
Write-Host "  Store        : CurrentUser\My"
Write-Host "  Friendly name: $FriendlyName"
Write-Host "  Thumbprint   : $($publicCert.Thumbprint)"
Write-Host "  Has private key: $($publicCert.HasPrivateKey)"
Write-Host "    -> hubw_locker.exe --lock will use cert.RawData as the TOTP master secret"
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "  1. Run hubw_locker.exe --lock             (locks this device)"
Write-Host "  2. Copy $FriendlyName.pem next to hubw_locker.exe on the admin workstation"
Write-Host "  3. Run: hubw_locker.exe --admin <device-serial>  (PIN will be required)"