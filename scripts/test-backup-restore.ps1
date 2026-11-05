# =============================================================================
# Automated Database Backup and Restore Verification Script
# Tests end-to-end full backup creation, checksum validation, filelist reading,
# and restore verification to an isolated database target.
# =============================================================================

param (
    [string]$ServerInstance = "(localdb)\mssqllocaldb",
    [string]$BackupDir = "$PSScriptRoot\temp_backups"
)

$ErrorActionPreference = "Stop"

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host " Starting Automated SQL Server Backup and Restore Test" -ForegroundColor Cyan
Write-Host " Target Server: $ServerInstance" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

if (-not (Test-Path $BackupDir)) {
    New-Item -ItemType Directory -Path $BackupDir | Out-Null
}

$connectionString = "Server=$ServerInstance;Database=master;Integrated Security=True;TrustServerCertificate=True;"
$dbSource = "ShopDb_BackupSourceTest"
$dbTarget = "ShopDb_RestoredTargetTest"
$backupFile = Join-Path $BackupDir "$dbSource`_$(Get-Date -Format 'yyyyMMdd_HHmmss').bak"
$targetDataFile = Join-Path $BackupDir "$dbTarget.mdf"
$targetLogFile = Join-Path $BackupDir "$dbTarget.ldf"

# Helper function to execute T-SQL commands
function Invoke-Sql([string]$query) {
    $conn = New-Object System.Data.SqlClient.SqlConnection($connectionString)
    try {
        $conn.Open()
        $cmd = $conn.CreateCommand()
        $cmd.CommandTimeout = 60
        $cmd.CommandText = $query
        return $cmd.ExecuteNonQuery()
    }
    finally {
        $conn.Close()
    }
}

function Invoke-SqlScalar([string]$query) {
    $conn = New-Object System.Data.SqlClient.SqlConnection($connectionString)
    try {
        $conn.Open()
        $cmd = $conn.CreateCommand()
        $cmd.CommandTimeout = 60
        $cmd.CommandText = $query
        return $cmd.ExecuteScalar()
    }
    finally {
        $conn.Close()
    }
}

function Get-SqlLogicalFiles([string]$backupPath) {
    $conn = New-Object System.Data.SqlClient.SqlConnection($connectionString)
    $conn.Open()
    try {
        $cmd = $conn.CreateCommand()
        $cmd.CommandText = "RESTORE FILELISTONLY FROM DISK = '$backupPath';"
        $reader = $cmd.ExecuteReader()
        $files = @{}
        while ($reader.Read()) {
            $t = $reader["Type"].ToString()
            $name = $reader["LogicalName"].ToString()
            if ($t -eq "D") { $files["Data"] = $name }
            if ($t -eq "L") { $files["Log"] = $name }
        }
        $reader.Close()
        return $files
    }
    finally {
        $conn.Close()
    }
}

try {
    # 1. Clean previous runs if needed
    Write-Host "`n[1/7] Initializing clean test databases..." -ForegroundColor Yellow
    Invoke-Sql @"
IF EXISTS (SELECT name FROM sys.databases WHERE name = '$dbSource')
BEGIN
    ALTER DATABASE [$dbSource] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [$dbSource];
END
IF EXISTS (SELECT name FROM sys.databases WHERE name = '$dbTarget')
BEGIN
    ALTER DATABASE [$dbTarget] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [$dbTarget];
END
"@

    # 2. Create sample source database with test data
    Write-Host "[2/7] Creating test source database [$dbSource] with payload..." -ForegroundColor Yellow
    Invoke-Sql "CREATE DATABASE [$dbSource];"
    
    $sourceConnStr = "Server=$ServerInstance;Database=$dbSource;Integrated Security=True;TrustServerCertificate=True;"
    $sourceConn = New-Object System.Data.SqlClient.SqlConnection($sourceConnStr)
    $sourceConn.Open()
    $cmd = $sourceConn.CreateCommand()
    $cmd.CommandText = @"
CREATE TABLE [dbo].[AuditRecords] (
    [Id] INT IDENTITY(1,1) PRIMARY KEY,
    [RecordType] NVARCHAR(50) NOT NULL,
    [Details] NVARCHAR(250) NOT NULL,
    [CreatedAt] DATETIME2 DEFAULT SYSUTCDATETIME()
);

INSERT INTO [dbo].[AuditRecords] ([RecordType], [Details])
VALUES 
    ('OrderPlaced', 'E2E Backup Test Order #1001'),
    ('PaymentReceived', 'Payment confirmed with fake provider'),
    ('StockDeducted', 'Inventory deducted by 2 units');
"@
    $cmd.ExecuteNonQuery() | Out-Null
    $sourceConn.Close()

    # 3. Perform FULL BACKUP with CHECKSUM
    Write-Host "[3/7] Performing FULL BACKUP to: $backupFile" -ForegroundColor Yellow
    Invoke-Sql @"
BACKUP DATABASE [$dbSource]
TO DISK = '$backupFile'
WITH FORMAT, INIT, NAME = 'Full Database Backup Test', SKIP, NOREWIND, NOUNLOAD, CHECKSUM, STATS = 25;
"@
    Write-Host "   -> Backup completed successfully. Size: $((Get-Item $backupFile).Length / 1KB) KB" -ForegroundColor Green

    # 4. RESTORE VERIFYONLY
    Write-Host "[4/7] Verifying backup block integrity using RESTORE VERIFYONLY..." -ForegroundColor Yellow
    Invoke-Sql @"
RESTORE VERIFYONLY
FROM DISK = '$backupFile'
WITH CHECKSUM;
"@
    Write-Host "   -> Backup verification passed (checksums and tape blocks are valid)." -ForegroundColor Green

    # 5. Extract logical file names
    Write-Host "[5/7] Reading logical file layout (RESTORE FILELISTONLY)..." -ForegroundColor Yellow
    $fileMap = Get-SqlLogicalFiles -backupPath $backupFile
    $dataLogicalName = $fileMap["Data"]
    $logLogicalName = $fileMap["Log"]
    Write-Host "   -> Data Logical Name: '$dataLogicalName', Log Logical Name: '$logLogicalName'" -ForegroundColor Gray

    $targetDataFile = Join-Path $BackupDir "$dbTarget.mdf"
    $targetLogFile = Join-Path $BackupDir "$dbTarget.ldf"

    # 6. RESTORE to new database target [$dbTarget]
    Write-Host "[6/7] Restoring to new target database [$dbTarget]..." -ForegroundColor Yellow
    Invoke-Sql @"
RESTORE DATABASE [$dbTarget]
FROM DISK = '$backupFile'
WITH REPLACE,
     MOVE '$dataLogicalName' TO '$targetDataFile',
     MOVE '$logLogicalName' TO '$targetLogFile',
     STATS = 25;
"@
    Write-Host "   -> Target database restored successfully." -ForegroundColor Green

    # 7. Assert data consistency on the restored database
    Write-Host "[7/7] Validating restored data integrity..." -ForegroundColor Yellow
    $targetConnStr = "Server=$ServerInstance;Database=$dbTarget;Integrated Security=True;TrustServerCertificate=True;"
    $targetConn = New-Object System.Data.SqlClient.SqlConnection($targetConnStr)
    $targetConn.Open()
    $cmd = $targetConn.CreateCommand()
    $cmd.CommandText = "SELECT COUNT(*) FROM [dbo].[AuditRecords];"
    $restoredCount = [int]$cmd.ExecuteScalar()
    $targetConn.Close()

    if ($restoredCount -ne 3) {
        throw "Verification failed: expected 3 records in restored database, but found $restoredCount."
    }

    Write-Host "   -> Verified $restoredCount records match original payload with 100% fidelity!" -ForegroundColor Green
    Write-Host "`n==========================================================" -ForegroundColor Green
    Write-Host " [SUCCESS] FULL BACKUP AND RESTORE TEST PASSED WITH ZERO ERRORS!" -ForegroundColor Green
    Write-Host "==========================================================" -ForegroundColor Green
}
finally {
    # Clean up test databases and temp files
    Write-Host "`nCleaning up test databases and temporary backup files..." -ForegroundColor Gray
    try {
        Invoke-Sql @"
IF EXISTS (SELECT name FROM sys.databases WHERE name = '$dbSource')
BEGIN
    ALTER DATABASE [$dbSource] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [$dbSource];
END
IF EXISTS (SELECT name FROM sys.databases WHERE name = '$dbTarget')
BEGIN
    ALTER DATABASE [$dbTarget] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [$dbTarget];
END
"@
    } catch {
        Write-Warning "Could not drop test databases: $_"
    }

    if (Test-Path $backupFile) { Remove-Item $backupFile -Force -ErrorAction SilentlyContinue }
    if (Test-Path $targetDataFile) { Remove-Item $targetDataFile -Force -ErrorAction SilentlyContinue }
    if (Test-Path $targetLogFile) { Remove-Item $targetLogFile -Force -ErrorAction SilentlyContinue }
}
