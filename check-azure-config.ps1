# Check Azure App Service Configuration
# This script verifies your API has all required settings

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Azure App Service Configuration Check" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

$appName = "togolesesolidarityapi"
$resourceGroup = "togosolidarity-rg"

# Check Azure CLI
try {
    az version > $null 2>&1
    Write-Host "✅ Azure CLI installed" -ForegroundColor Green
} catch {
    Write-Host "❌ Azure CLI not installed" -ForegroundColor Red
    Write-Host "Install from: https://aka.ms/installazurecliwindows" -ForegroundColor Yellow
    exit 1
}

# Login check
Write-Host "Checking Azure login..." -ForegroundColor Yellow
$account = az account show 2>$null | ConvertFrom-Json
if (!$account) {
    Write-Host "Not logged in. Logging in..." -ForegroundColor Yellow
    az login
    $account = az account show | ConvertFrom-Json
}

Write-Host "✅ Logged in as: $($account.user.name)" -ForegroundColor Green
Write-Host ""

# Check App Service exists
Write-Host "Checking if App Service exists..." -ForegroundColor Yellow
$appService = az webapp show --name $appName --resource-group $resourceGroup 2>$null | ConvertFrom-Json

if (!$appService) {
    Write-Host "❌ App Service '$appName' not found in resource group '$resourceGroup'" -ForegroundColor Red
    Write-Host "Please verify the names are correct" -ForegroundColor Yellow
    exit 1
}

Write-Host "✅ App Service found" -ForegroundColor Green
Write-Host "   State: $($appService.state)" -ForegroundColor Gray
Write-Host "   URL: https://$($appService.defaultHostName)" -ForegroundColor Gray
Write-Host ""

# Check Connection Strings
Write-Host "Checking connection strings..." -ForegroundColor Yellow
$connectionStrings = az webapp config connection-string list `
    --name $appName `
    --resource-group $resourceGroup 2>$null | ConvertFrom-Json

if ($connectionStrings -and $connectionStrings.Count -gt 0) {
    Write-Host "✅ Connection strings configured:" -ForegroundColor Green
    $connectionStrings | ForEach-Object {
        Write-Host "   - $($_.name) ($($_.type))" -ForegroundColor White
    }
    
    # Check for WebConnectionString specifically
    $hasWebConn = $connectionStrings | Where-Object { $_.name -eq "WebConnectionString" }
    if ($hasWebConn) {
        Write-Host "   ✅ WebConnectionString found" -ForegroundColor Green
    } else {
        Write-Host "   ⚠️  WebConnectionString NOT found (API expects this)" -ForegroundColor Yellow
    }
} else {
    Write-Host "❌ No connection strings configured!" -ForegroundColor Red
    Write-Host "   API will fail without database connection" -ForegroundColor Yellow
}
Write-Host ""

# Check App Settings
Write-Host "Checking application settings..." -ForegroundColor Yellow
$appSettings = az webapp config appsettings list `
    --name $appName `
    --resource-group $resourceGroup 2>$null | ConvertFrom-Json

$requiredSettings = @("signingkey-secret")
$foundSettings = @()
$missingSettings = @()

foreach ($setting in $requiredSettings) {
    $found = $appSettings | Where-Object { $_.name -eq $setting }
    if ($found) {
        $foundSettings += $setting
    } else {
        $missingSettings += $setting
    }
}

if ($foundSettings.Count -gt 0) {
    Write-Host "✅ Found required settings:" -ForegroundColor Green
    $foundSettings | ForEach-Object { Write-Host "   - $_" -ForegroundColor White }
}

if ($missingSettings.Count -gt 0) {
    Write-Host "❌ Missing required settings:" -ForegroundColor Red
    $missingSettings | ForEach-Object { Write-Host "   - $_" -ForegroundColor Yellow }
}
Write-Host ""

# Check recent logs for errors
Write-Host "Fetching recent logs..." -ForegroundColor Yellow
Write-Host "(This might take a moment...)" -ForegroundColor Gray
Write-Host ""

try {
    $logs = az webapp log tail --name $appName --resource-group $resourceGroup --provider application 2>&1
    
    if ($logs -match "ERROR" -or $logs -match "Exception") {
        Write-Host "⚠️  Errors found in logs:" -ForegroundColor Yellow
        Write-Host $logs | Select-String -Pattern "(ERROR|Exception)" | Select-Object -First 5
    } else {
        Write-Host "No recent errors in logs (this is good!)" -ForegroundColor Green
    }
} catch {
    Write-Host "⚠️  Could not fetch logs. Enable logging in Azure Portal:" -ForegroundColor Yellow
    Write-Host "   App Service → App Service logs → Turn on Application logging" -ForegroundColor White
}

Write-Host ""
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Recommendations" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

if ($missingSettings.Count -gt 0 -or !$connectionStrings -or $connectionStrings.Count -eq 0) {
    Write-Host "🔧 Configuration Issues Found!" -ForegroundColor Yellow
    Write-Host ""
    
    if (!$connectionStrings -or $connectionStrings.Count -eq 0) {
        Write-Host "1. Add database connection string:" -ForegroundColor White
        Write-Host "   az webapp config connection-string set ``" -ForegroundColor Gray
        Write-Host "     --name $appName ``" -ForegroundColor Gray
        Write-Host "     --resource-group $resourceGroup ``" -ForegroundColor Gray
        Write-Host "     --connection-string-type SQLServer ``" -ForegroundColor Gray
        Write-Host "     --settings WebConnectionString=`"<your-connection-string>`"" -ForegroundColor Gray
        Write-Host ""
    }
    
    if ($missingSettings -contains "signingkey-secret") {
        Write-Host "2. Add JWT signing key:" -ForegroundColor White
        Write-Host "   az webapp config appsettings set ``" -ForegroundColor Gray
        Write-Host "     --name $appName ``" -ForegroundColor Gray
        Write-Host "     --resource-group $resourceGroup ``" -ForegroundColor Gray
        Write-Host "     --settings signingkey-secret=`"<your-base64-secret>`"" -ForegroundColor Gray
        Write-Host ""
        Write-Host "   Get the secret from: TogolesAssociationSystem.API\appsettings.Development.json" -ForegroundColor Gray
        Write-Host ""
    }
    
    Write-Host "3. Restart the app service after adding settings:" -ForegroundColor White
    Write-Host "   az webapp restart --name $appName --resource-group $resourceGroup" -ForegroundColor Gray
    Write-Host ""
}

Write-Host "📊 To view live logs:" -ForegroundColor Cyan
Write-Host "   Portal: https://portal.azure.com/#@/resource/subscriptions//resourceGroups/$resourceGroup/providers/Microsoft.Web/sites/$appName/logStream" -ForegroundColor White
Write-Host "   OR run: az webapp log tail --name $appName --resource-group $resourceGroup" -ForegroundColor White
Write-Host ""

Write-Host "🔍 To debug 500 errors:" -ForegroundColor Cyan
Write-Host "   1. Enable logging in Portal (App Service logs)" -ForegroundColor White
Write-Host "   2. Watch log stream while testing login" -ForegroundColor White
Write-Host "   3. Look for exception messages" -ForegroundColor White
Write-Host ""
