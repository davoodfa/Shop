# =============================================================================
# Production SQL Server Backup Script with Retention Policy
# Usage: powershell -File scripts/backup.ps1 -BackupType Full -RetentionDays 30
# =============================================================================

param (
    [string]$ServerInstance = "sqlserver,1433",
    [string]$DatabaseName = "ShopDb",
    [string]$BackupDir = "C:\backups\sql",
    [ValidateSet("Full", "Diff", "Log")]
    [string]$BackupType = "Full",
    [int]$RetentionDays = 30
)

$ErrorActionPreference = "Stop"
$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"

if (-not (Test-Path $BackupDir)) {
    New-Item -ItemType Directory -Path $BackupDir -Force | Out-Null
}

$ext = switch ($BackupType) {
    "Full" { "bak" }
    "Diff" { "dif" }
    "Log"  { "trn" }
}

$backupFile = Join-Path $BackupDir "$($DatabaseName)_$($BackupType)_$timestamp.$ext"
Write-Host "[INFO] Starting $BackupType backup for database '$DatabaseName'..." -ForegroundColor Cyan

$connStr = "Server=$ServerInstance;Database=master;Integrated Security=True;TrustServerCertificate=True;"
if ($env:ConnectionStrings__DefaultConnection) {
    $connStr = $env:ConnectionStrings__DefaultConnection
}

$sql = switch ($BackupType) {
    "Full" {
        "BACKUP DATABASE [$DatabaseName] TO DISK = N'$backupFile' WITH FORMAT, INIT, NAME = N'$DatabaseName-Full', SKIP, NOREWIND, NOUNLOAD, COMPRESSION, CHECKSUM, STATS = 10;"
    }
    "Diff" {
        "BACKUP DATABASE [$DatabaseName] TO DISK = N'$backupFile' WITH DIFFERENTIAL, FORMAT, INIT, NAME = N'$DatabaseName-Diff', SKIP, NOREWIND, NOUNLOAD, COMPRESSION, CHECKSUM, STATS = 10;"
    }
    "Log" {
        "BACKUP LOG [$DatabaseName] TO DISK = N'$backupFile' WITH FORMAT, INIT, NAME = N'$DatabaseName-Log', SKIP, NOREWIND, NOUNLOAD, COMPRESSION, CHECKSUM, STATS = 10;"
    }
}

$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
try {
    $conn.Open()
    $cmd = $conn.CreateCommand()
    $cmd.CommandTimeout = 3600 # 1 hour timeout for large databases
    $cmd.CommandText = $sql
    $cmd.ExecuteNonQuery() | Out-Null

    # Verify backup checksum
    $verifyCmd = $conn.CreateCommand()
    $verifyCmd.CommandText = "RESTORE VERIFYONLY FROM DISK = N'$backupFile' WITH CHECKSUM;"
    $verifyCmd.ExecuteNonQuery() | Out-Null

    Write-Host "[SUCCESS] $BackupType backup created and verified: $backupFile" -ForegroundColor Green

    # Rotate old backups
    Write-Host "[INFO] Rotating backups older than $RetentionDays days..." -ForegroundColor Gray
    Get-ChildItem -Path $BackupDir -Filter "$($DatabaseName)_*" | Where-Object {
        $_.LastWriteTime -lt (Get-Date).AddDays(-$RetentionDays)
    } | Remove-Item -Force
}
finally {
    $conn.Close()
}
