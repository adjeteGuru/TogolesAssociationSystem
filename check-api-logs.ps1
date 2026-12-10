# Check Azure API Logs for 500 Error
# This script retrieves the latest error logs from your Azure App Service

$appName = "togolesesolidarityapi"
$resourceGroup = "togosolidarity-rg"

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Azure API Error Log Viewer" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

# Check Azure CLI
try {
    az version > $null 2>&1
} catch {
    Write-Host "❌ Azure CLI not installed" -ForegroundColor Red
    exit 1
}

# Login check
$account = az account show 2>$null | ConvertFrom-Json
if (!$account) {
    Write-Host "Logging in to Azure..." -ForegroundColor Yellow
    az login
}

Write-Host "Fetching latest logs..." -ForegroundColor Yellow
Write-Host ""

# Get log stream (last 100 lines)
Write-Host "Recent Application Logs:" -ForegroundColor Cyan
Write-Host "================================" -ForegroundColor Gray

az webapp log tail --name $appName --resource-group $resourceGroup --lines 100

# Also check if there are any startup errors
Write-Host ""
Write-Host "Checking for startup errors..." -ForegroundColor Yellow
Write-Host ""

$logPath = "LogFiles/Application"
az webapp log download --name $appName --resource-group $resourceGroup --log-file app-logs.zip

if (Test-Path "app-logs.zip") {
    Expand-Archive -Path "app-logs.zip" -DestinationPath "./app-logs" -Force
    
    Write-Host "Latest error logs:" -ForegroundColor Cyan
    Get-ChildItem "./app-logs" -Recurse -Filter "*.txt" | 
        ForEach-Object {
            $content = Get-Content $_.FullName -Tail 50
            if ($content -match "error|exception|fail") {
                Write-Host "File: $($_.Name)" -ForegroundColor Yellow
                $content | Select-String -Pattern "error|exception|fail" -Context 2,2
            }
        }
    
    Remove-Item "app-logs.zip" -Force
    Remove-Item "./app-logs" -Recurse -Force
}

Write-Host ""
Write-Host "Common 500 Error Causes:" -ForegroundColor Cyan
Write-Host "  1. Missing signingkey-secret" -ForegroundColor White
Write-Host "  2. Database connection failure" -ForegroundColor White
Write-Host "  3. Missing configuration settings" -ForegroundColor White
Write-Host ""
