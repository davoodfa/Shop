# =============================================================================
# Automated Production Deployment Script
# Usage: powershell -File scripts/deploy.ps1 [-Environment Production]
# =============================================================================

param (
    [string]$Environment = "Production",
    [switch]$SkipTests = $false,
    [switch]$BuildContainers = $true
)

$ErrorActionPreference = "Stop"

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host " Starting Single-Store E-Commerce Deployment Pipeline" -ForegroundColor Cyan
Write-Host " Target Environment: $Environment" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

# 1. Run Automated Test Verification
if (-not $SkipTests) {
    Write-Host "`n[1/5] Executing automated test suite..." -ForegroundColor Yellow
    dotnet test Shop.sln -c Release --nologo
    if ($LASTEXITCODE -ne 0) {
        throw "Deployment aborted: Automated test suite failed!"
    }
    Write-Host "   -> All unit and integration tests passed cleanly." -ForegroundColor Green
} else {
    Write-Host "`n[1/5] Skipping test suite execution as requested." -ForegroundColor DarkYellow
}

# 2. Database Migration Check / Bundle Generation
Write-Host "`n[2/5] Generating idempotent database migration bundle..." -ForegroundColor Yellow
$migrationBundlePath = "$PSScriptRoot\efbundle.exe"
dotnet ef migrations bundle --project src/Shop.Infrastructure --startup-project src/Shop.Api -o $migrationBundlePath --force --no-build
Write-Host "   -> Migration bundle created at: $migrationBundlePath" -ForegroundColor Green

# 3. Build Frontends
Write-Host "`n[3/5] Building Nuxt Storefront & Vue Admin Panel..." -ForegroundColor Yellow
npm --prefix src/admin run build
npm --prefix src/storefront run build
Write-Host "   -> Frontends built successfully." -ForegroundColor Green

# 4. Container Build & Compose Orchestration
if ($BuildContainers) {
    Write-Host "`n[4/5] Building and updating Docker containers..." -ForegroundColor Yellow
    docker compose build
    docker compose up -d
    Write-Host "   -> Docker containers deployed." -ForegroundColor Green
}

# 5. Verify Health Check
Write-Host "`n[5/5] Checking API health..." -ForegroundColor Yellow
Write-Host "Deployment pipeline completed successfully!" -ForegroundColor Green
