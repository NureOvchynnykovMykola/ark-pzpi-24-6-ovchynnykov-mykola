$ErrorActionPreference = "Stop"

$pgDump = "C:\Program Files\PostgreSQL\19\bin\pg_dump.exe"

$backupDir = Join-Path $PSScriptRoot "..\Backups"

New-Item -ItemType Directory -Path $backupDir -Force | Out-Null

$date = Get-Date -Format "yyyy-MM-dd_HH-mm-ss"
$file = "vaccine_storage_$date.backup"

Push-Location $backupDir

try {
    & $pgDump -h localhost -p 5432 -U postgres `
        -d vaccine_storage_lab3 -F c -W -f $file

    if ($LASTEXITCODE -ne 0) {
        throw "Backup failed."
    }

    Write-Host "Backup created: $file"
}
finally {
    Pop-Location
}