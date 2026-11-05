# =============================================================================
# Production SQL Server Restore Script
# Usage: powershell -File scripts/restore.ps1 -BackupFilePath C:\backups\sql\ShopDb_Full_20261106.bak -TargetDatabase ShopDb_Restored
# =============================================================================

param (
    [Parameter(Mandatory=$true)]
    [string]$BackupFilePath,
    [string]$ServerInstance = "sqlserver,1433",
    [string]$TargetDatabase = "ShopDb",
    [string]$DataFilesDir = "C:\Program Files\Microsoft SQL Server\MSSQL15.MSSQLSERVER\MSSQL\DATA"
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path $BackupFilePath)) {
    throw "Backup file not found at path: $BackupFilePath"
}

Write-Host "[WARNING] About to restore database '$TargetDatabase' from '$BackupFilePath'." -ForegroundColor Yellow
$connStr = "Server=$ServerInstance;Database=master;Integrated Security=True;TrustServerCertificate=True;"
if ($env:ConnectionStrings__DefaultConnection) {
    $connStr = $env:ConnectionStrings__DefaultConnection
}

$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
try {
    $conn.Open()

    # 1. Verify Checksum
    Write-Host "[1/4] Verifying backup checksum..." -ForegroundColor Cyan
    $verifyCmd = $conn.CreateCommand()
    $verifyCmd.CommandText = "RESTORE VERIFYONLY FROM DISK = N'$BackupFilePath' WITH CHECKSUM;"
    $verifyCmd.ExecuteNonQuery() | Out-Null

    # 2. Extract logical file names
    Write-Host "[2/4] Extracting logical names from backup header..." -ForegroundColor Cyan
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = "RESTORE FILELISTONLY FROM DISK = N'$BackupFilePath';"
    $reader = $cmd.ExecuteReader()
    $dataLogical = ""
    $logLogical = ""
    while ($reader.Read()) {
        $t = $reader["Type"].ToString()
        if ($t -eq "D") { $dataLogical = $reader["LogicalName"].ToString() }
        if ($t -eq "L") { $logLogical = $reader["LogicalName"].ToString() }
    }
    $reader.Close()

    # 3. Terminate active sessions on target DB
    Write-Host "[3/4] Terminating active connections to '$TargetDatabase'..." -ForegroundColor Cyan
    $killCmd = $conn.CreateCommand()
    $killCmd.CommandText = @"
IF EXISTS (SELECT name FROM sys.databases WHERE name = N'$TargetDatabase')
BEGIN
    ALTER DATABASE [$TargetDatabase] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
END
"@
    $killCmd.ExecuteNonQuery() | Out-Null

    # 4. Perform Restore
    Write-Host "[4/4] Restoring database..." -ForegroundColor Cyan
    $targetMdf = Join-Path $DataFilesDir "$TargetDatabase.mdf"
    $targetLdf = Join-Path $DataFilesDir "$TargetDatabase`_log.ldf"

    $restoreCmd = $conn.CreateCommand()
    $restoreCmd.CommandTimeout = 7200
    $restoreCmd.CommandText = @"
RESTORE DATABASE [$TargetDatabase]
FROM DISK = N'$BackupFilePath'
WITH REPLACE,
     MOVE N'$dataLogical' TO N'$targetMdf',
     MOVE N'$logLogical' TO N'$targetLdf',
     RECOVERY,
     STATS = 10;

ALTER DATABASE [$TargetDatabase] SET MULTI_USER;
"@
    $restoreCmd.ExecuteNonQuery() | Out-Null

    Write-Host "[SUCCESS] Database '$TargetDatabase' restored successfully!" -ForegroundColor Green
}
finally {
    $conn.Close()
}
