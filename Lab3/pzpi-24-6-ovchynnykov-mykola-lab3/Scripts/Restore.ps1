$ErrorActionPreference = "Stop"

$pgRestore = "C:\Program Files\PostgreSQL\19\bin\pg_restore.exe"

$backupDir = Join-Path $PSScriptRoot "..\Backups"

$backup = Get-ChildItem $backupDir -Filter "*.backup" |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

if ($null -eq $backup) {
    throw "Backup file not found."
}

Push-Location $backupDir

try {
    & $pgRestore -h localhost -p 5432 -U postgres `
        -d vaccine_storage_lab3_restore `
        --exit-on-error --single-transaction -W $backup.Name

    if ($LASTEXITCODE -ne 0) {
        throw "Restore failed."
    }

    Write-Host "Database restored successfully."
}
finally {
    Pop-Location
}