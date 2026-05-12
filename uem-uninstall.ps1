$destination = "$env:ProgramData\Airwatch\hubw_locker"
$patterns = '*.json','hubw_locker.exe'

Get-ChildItem -Recurse -File | Where-Object { $name = $_.Name;   $patterns | Where-Object { $name -like $_ }} | Remove-Item -Force

if(Test-Path $destination) {
    Remove-Item -Path $destination -Recurse -Force
}
