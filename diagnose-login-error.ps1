# Diagnose 500 Error on Login
# This script checks all common causes of login failures

$appName = "togolesesolidarityapi"
$resourceGroup = "togosolidarity-rg"

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Login 500 Error Diagnostics" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

# Check Azure CLI
try {
    az version > $null 2>&1
} catch {
    Write-Host "❌ Azure CLI not installed" -ForegroundColor Red
    exit 1
}

# Login
$account = az account show 2>$null | ConvertFrom-Json
if (!$account) {
    az login
    $account = az account show | ConvertFrom-Json
}

Write-Host "✅ Logged in as: $($account.user.name)" -ForegroundColor Green
Write-Host ""

# 1. Check App Settings
Write-Host "1. Checking App Settings..." -ForegroundColor Cyan
Write-Host "─────────────────────────────" -ForegroundColor Gray

$settings = az webapp config appsettings list --name $appName --resource-group $resourceGroup | ConvertFrom-Json

$requiredSettings = @(
    "signingkey-secret",
    "ASPNETCORE_ENVIRONMENT",
    "Stripe__SecretKey",
    "Stripe__PublishableKey",
    "Stripe__WebhookSecret"
)

$missing = @()
foreach ($setting in $requiredSettings) {
    $found = $settings | Where-Object { $_.name -eq $setting }
    if ($found) {
        Write-Host "  ✅ $setting" -ForegroundColor Green
    } else {
        Write-Host "  ❌ $setting (MISSING!)" -ForegroundColor Red
        $missing += $setting
    }
}

if ($missing.Count -gt 0) {
    Write-Host ""
    Write-Host "⚠️  Missing settings detected!" -ForegroundColor Yellow
    Write-Host "Run: .\one-time-azure-setup.ps1" -ForegroundColor White
    Write-Host ""
}

# 2. Check Connection String
Write-Host ""
Write-Host "2. Checking Database Connection String..." -ForegroundColor Cyan
Write-Host "───────────────────────────────────────────" -ForegroundColor Gray

$connStrings = az webapp config connection-string list --name $appName --resource-group $resourceGroup | ConvertFrom-Json

if ($connStrings.WebConnectionString) {
    Write-Host "  ✅ WebConnectionString exists" -ForegroundColor Green
} else {
    Write-Host "  ❌ WebConnectionString MISSING!" -ForegroundColor Red
    Write-Host "  Run: .\one-time-azure-setup.ps1" -ForegroundColor White
}

# 3. Check App Status
Write-Host ""
Write-Host "3. Checking App Service Status..." -ForegroundColor Cyan
Write-Host "────────────────────────────────" -ForegroundColor Gray

$appStatus = az webapp show --name $appName --resource-group $resourceGroup | ConvertFrom-Json

Write-Host "  State: $($appStatus.state)" -ForegroundColor $(if ($appStatus.state -eq "Running") { "Green" } else { "Red" })
Write-Host "  Enabled: $($appStatus.enabled)" -ForegroundColor $(if ($appStatus.enabled) { "Green" } else { "Red" })

# 4. Test API Endpoint
Write-Host ""
Write-Host "4. Testing API Endpoint..." -ForegroundColor Cyan
Write-Host "─────────────────────────────" -ForegroundColor Gray

try {
    $response = Invoke-WebRequest -Uri "https://togolesesolidarityapi-dxanh3ckcwfxfeds.centralindia-01.azurewebsites.net/swagger" -Method GET -ErrorAction Stop
    Write-Host "  ✅ API is responding (Status: $($response.StatusCode))" -ForegroundColor Green
} catch {
    Write-Host "  ❌ API not responding: $($_.Exception.Message)" -ForegroundColor Red
}

# 5. Check Recent Logs
Write-Host ""
Write-Host "5. Checking Recent Error Logs..." -ForegroundColor Cyan
Write-Host "───────────────────────────────────" -ForegroundColor Gray

Write-Host "  Fetching last 20 log entries..." -ForegroundColor Gray
Write-Host ""

az webapp log tail --name $appName --resource-group $resourceGroup --lines 20

Write-Host ""
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Diagnostic Summary" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

if ($missing.Count -eq 0 -and $connStrings.WebConnectionString) {
    Write-Host "✅ Configuration looks good!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Next steps:" -ForegroundColor Cyan
    Write-Host "  1. Check the logs above for specific error" -ForegroundColor White
    Write-Host "  2. Try the login again and watch log stream:" -ForegroundColor White
    Write-Host "     az webapp log tail --name $appName --resource-group $resourceGroup" -ForegroundColor Gray
    Write-Host ""
} else {
    Write-Host "❌ Configuration issues detected!" -ForegroundColor Red
    Write-Host ""
    Write-Host "Fix by running:" -ForegroundColor Yellow
    Write-Host "  .\one-time-azure-setup.ps1" -ForegroundColor White
    Write-Host ""
}

Write-Host "For detailed error, try login while watching:" -ForegroundColor Cyan
Write-Host "  az webapp log tail --name $appName --resource-group $resourceGroup" -ForegroundColor White
Write-Host ""
