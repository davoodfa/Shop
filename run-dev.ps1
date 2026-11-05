# =============================================================================
# Antigravity Shop - 1-Click Local Development Runner
# Opens Backend API, Storefront (Nuxt 4), and Admin Panel (Vue 3) in separate windows
# =============================================================================

$rootDir = $PSScriptRoot

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host " Starting Antigravity Shop Full Stack Development Server" -ForegroundColor Cyan
Write-Host " Root Directory: $rootDir" -ForegroundColor Gray
Write-Host "==========================================================" -ForegroundColor Cyan

# 1. Start Backend API (.NET 10)
Write-Host "`n[1/3] Starting Backend API on http://localhost:5000..." -ForegroundColor Yellow
Start-Process powershell -WorkingDirectory "$rootDir/src/Shop.Api" -ArgumentList "-NoExit", "-Command", "`$Host.UI.RawUI.WindowTitle = 'Backend API (Port 5000)'; Write-Host 'Running Shop.Api on http://localhost:5000...' -ForegroundColor Green; dotnet run --launch-profile http"

# 2. Start Admin Panel (Vue 3 / Vuetify / Vite)
Write-Host "[2/3] Starting Admin Panel on http://localhost:3001..." -ForegroundColor Yellow
Start-Process powershell -WorkingDirectory "$rootDir/src/admin" -ArgumentList "-NoExit", "-Command", "`$Host.UI.RawUI.WindowTitle = 'Admin Panel (Port 3001)'; Write-Host 'Running Admin Panel on http://localhost:3001...' -ForegroundColor Green; npm run dev"

# 3. Start Storefront (Nuxt 4 / Vue 3 SSR)
Write-Host "[3/3] Starting Storefront on http://localhost:3000..." -ForegroundColor Yellow
Start-Process powershell -WorkingDirectory "$rootDir/src/storefront" -ArgumentList "-NoExit", "-Command", "`$Host.UI.RawUI.WindowTitle = 'Storefront (Port 3000)'; Write-Host 'Running Nuxt 4 Storefront on http://localhost:3000...' -ForegroundColor Green; npm run dev"

Write-Host "`nWaiting 5 seconds for services to initialize..." -ForegroundColor Gray
Start-Sleep -Seconds 5

# Open URLs in Default Browser
Start-Process "http://localhost:3000"
Start-Process "http://localhost:3001"
Start-Process "http://localhost:5000/scalar/v1"

Write-Host "`nAll services have been launched successfully!" -ForegroundColor Green
Write-Host "----------------------------------------------------------" -ForegroundColor Gray
Write-Host " Storefront (خرید و فروشگاه):   http://localhost:3000" -ForegroundColor White
Write-Host " Admin Panel (مدیریت فروشگاه): http://localhost:3001" -ForegroundColor White
Write-Host " Backend API (مستندات Scalar): http://localhost:5000/scalar/v1" -ForegroundColor White
Write-Host " Health Check (سلامت سرور):     http://localhost:5000/health" -ForegroundColor White
Write-Host "----------------------------------------------------------" -ForegroundColor Gray
Write-Host " حساب پیش‌فرض مدیر ارشد (SuperAdmin):" -ForegroundColor Cyan
Write-Host " ایمیل: admin@shop.local" -ForegroundColor Yellow
Write-Host " رمز:   Admin@123456" -ForegroundColor Yellow
Write-Host "==========================================================" -ForegroundColor Cyan
