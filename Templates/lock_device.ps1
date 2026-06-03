# Description: Run hubw_locker in lock mode
# Execution Context: User Context with Admin Privileges
# Execution Architecture: EITHER64OR32BIT
# Timeout: 30

# Path where hubw_locker.exe is installed. Adjust if needed.
$installDir = "C:\ProgramData\Airwatch\hubw_locker"
$exePath    = Join-Path $installDir "hubw_locker.exe"

# Launch hubw_locker.exe in the active user session (Hub runs as SYSTEM)
if (-not (Test-Path $exePath)) {
    Write-Error "hubw_locker.exe not found at: $exePath"
    exit 2
} else {
  Start-Process -FilePath $exePath -ArgumentList "--lock" -WorkingDirectory $installDir
  Write-Output "Launched hubw_locker.exe"
}