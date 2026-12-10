# FINAL DIAGNOSTIC AND FIX - 500.30 Error
# This script checks everything and offers to fix automatically

$ErrorActionPreference = "Stop"
$appName = "togolesesolidarityapi"
$resourceGroup = "togosolidarity-rg"

Write-Host "============================================" -ForegroundColor Red
Write-Host "FINAL 500.30 ERROR DIAGNOSTIC AND FIX" -ForegroundColor Red
Write-Host "============================================" -ForegroundColor Red
Write-Host ""

# Check Azure CLI
try {
    az version > $null 2>&1
    Write-Host "✅ Azure CLI found" -ForegroundColor Green
} catch {
    Write-Host "❌ Azure CLI not installed" -ForegroundColor Red
    Write-Host "Install from: https://aka.ms/installazurecliwindows" -ForegroundColor Yellow
    exit 1
}

# Login check
Write-Host "Checking Azure authentication..." -ForegroundColor Yellow
$account = az account show 2>$null | ConvertFrom-Json
if (!$account) {
    Write-Host "Please login to Azure..." -ForegroundColor Yellow
    az login
    $account = az account show | ConvertFrom-Json
}
Write-Host "✅ Logged in as: $($account.user.name)" -ForegroundColor Green
Write-Host ""

Write-Host "============================================" -ForegroundColor Cyan
Write-Host "STEP 1: CHECKING CONFIGURATION" -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""

# Check if appsettings.Production.json exists
$productionFile = "TogolesAssociationSystem.API\appsettings.Production.json"
$hasProductionFile = Test-Path $productionFile

if ($hasProductionFile) {
    Write-Host "✅ Found appsettings.Production.json" -ForegroundColor Green
    Write-Host ""

    # Load and check production settings
    $prodSettings = Get-Content $productionFile | ConvertFrom-Json

    Write-Host "Checking appsettings.Production.json:" -ForegroundColor White
    Write-Host "──────────────────────────────────────" -ForegroundColor Gray

    $productionMissing = @()

    # Check JWT key
    if ([string]::IsNullOrWhiteSpace($prodSettings.'signingkey-secret')) {
        Write-Host "  ❌ signingkey-secret (empty)" -ForegroundColor Red
        $productionMissing += "signingkey-secret"
    } else {
        Write-Host "  ✅ signingkey-secret" -ForegroundColor Green
    }

    # Check connection string
    if ([string]::IsNullOrWhiteSpace($prodSettings.ConnectionStrings.WebConnectionString)) {
        Write-Host "  ❌ WebConnectionString (empty)" -ForegroundColor Red
        $productionMissing += "WebConnectionString"
    } else {
        Write-Host "  ✅ WebConnectionString" -ForegroundColor Green
    }

    # Check Stripe settings
    if ([string]::IsNullOrWhiteSpace($prodSettings.Stripe.SecretKey)) {
        Write-Host "  ❌ Stripe__SecretKey (empty)" -ForegroundColor Red
        $productionMissing += "Stripe__SecretKey"
    } else {
        Write-Host "  ✅ Stripe__SecretKey" -ForegroundColor Green
    }

    Write-Host ""

    if ($productionMissing.Count -gt 0) {
        Write-Host "============================================" -ForegroundColor Yellow
        Write-Host "CONFIGURATION INCOMPLETE!" -ForegroundColor Yellow
        Write-Host "============================================" -ForegroundColor Yellow
        Write-Host ""
        Write-Host "Your appsettings.Production.json has empty values." -ForegroundColor White
        Write-Host ""
        Write-Host "Would you like to CONFIGURE IT NOW? (Y/N): " -ForegroundColor Green -NoNewline
        $fix = Read-Host

        if ($fix -eq 'Y' -or $fix -eq 'y') {
            Write-Host ""
            Write-Host "Running configuration script..." -ForegroundColor Yellow
            & .\configure-production-appsettings.ps1

            Write-Host ""
            Write-Host "✅ Configuration complete!" -ForegroundColor Green
            Write-Host ""
            Write-Host "Next step: Deploy to Azure" -ForegroundColor Cyan
            Write-Host "  git add TogolesAssociationSystem.API/appsettings.Production.json" -ForegroundColor Gray
            Write-Host "  git commit -m 'Configure production settings'" -ForegroundColor Gray
            Write-Host "  git push origin master" -ForegroundColor Gray
        } else {
            Write-Host ""
            Write-Host "To configure manually, run:" -ForegroundColor Cyan
            Write-Host "  .\configure-production-appsettings.ps1" -ForegroundColor White
        }

        exit 0
    }

    Write-Host "✅ appsettings.Production.json is configured!" -ForegroundColor Green
    Write-Host ""
    Write-Host "⚠️  Make sure you've deployed this file to Azure!" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Check if deployed? (Y/N): " -ForegroundColor Yellow -NoNewline
    $checkDeployed = Read-Host

    if ($checkDeployed -eq 'Y' -or $checkDeployed -eq 'y') {
        Write-Host ""
        Write-Host "Checking if file was committed..." -ForegroundColor Yellow

        $gitStatus = git status --porcelain $productionFile 2>&1

        if ([string]::IsNullOrWhiteSpace($gitStatus)) {
            Write-Host "✅ File is committed" -ForegroundColor Green

            # Check if pushed
            $localCommit = git rev-parse HEAD
            $remoteCommit = git rev-parse origin/master 2>$null

            if ($localCommit -eq $remoteCommit) {
                Write-Host "✅ File is pushed to GitHub" -ForegroundColor Green
                Write-Host ""
                Write-Host "Wait for GitHub Actions deployment to complete," -ForegroundColor Cyan
                Write-Host "then your API should work!" -ForegroundColor Green
            } else {
                Write-Host "⚠️  Local changes not pushed!" -ForegroundColor Yellow
                Write-Host ""
                Write-Host "Push now? (Y/N): " -ForegroundColor Yellow -NoNewline
                $pushNow = Read-Host

                if ($pushNow -eq 'Y' -or $pushNow -eq 'y') {
                    git push origin master
                    Write-Host "✅ Pushed! Wait for deployment (~2 min)" -ForegroundColor Green
                }
            }
        } else {
            Write-Host "⚠️  File not committed!" -ForegroundColor Yellow
            Write-Host ""
            Write-Host "Commit and push now? (Y/N): " -ForegroundColor Yellow -NoNewline
            $commitNow = Read-Host

            if ($commitNow -eq 'Y' -or $commitNow -eq 'y') {
                git add $productionFile
                git commit -m "Configure production settings"
                git push origin master
                Write-Host "✅ Deployed! Wait ~2 minutes for GitHub Actions" -ForegroundColor Green
            }
        }
    }

    exit 0
}

# If no Production file, check Azure App Service Configuration
Write-Host "ℹ️  No appsettings.Production.json found" -ForegroundColor Cyan
Write-Host "   Checking Azure App Service Configuration instead..." -ForegroundColor Gray
Write-Host ""

# Get all current settings
$currentSettings = az webapp config appsettings list --name $appName --resource-group $resourceGroup | ConvertFrom-Json
$currentConnStrings = az webapp config connection-string list --name $appName --resource-group $resourceGroup | ConvertFrom-Json

# Required settings
$requiredSettings = @{
    "signingkey-secret" = "JWT signing key"
    "ASPNETCORE_ENVIRONMENT" = "Environment setting"
    "Stripe__PublishableKey" = "Stripe publishable key"
    "Stripe__SecretKey" = "Stripe secret key"
    "Stripe__WebhookSecret" = "Stripe webhook secret"
}

$missingSettings = @()
$hasSettings = @()

Write-Host "Required App Settings:" -ForegroundColor White
Write-Host "─────────────────────────" -ForegroundColor Gray
foreach ($key in $requiredSettings.Keys) {
    $found = $currentSettings | Where-Object { $_.name -eq $key }
    if ($found) {
        Write-Host "  ✅ $key" -ForegroundColor Green
        $hasSettings += $key
    } else {
        Write-Host "  ❌ $key (MISSING!)" -ForegroundColor Red
        $missingSettings += $key
    }
}

Write-Host ""
Write-Host "Connection Strings:" -ForegroundColor White
Write-Host "───────────────────" -ForegroundColor Gray
if ($currentConnStrings.PSObject.Properties.Name -contains "WebConnectionString") {
    Write-Host "  ✅ WebConnectionString" -ForegroundColor Green
} else {
    Write-Host "  ❌ WebConnectionString (MISSING!)" -ForegroundColor Red
    $missingSettings += "WebConnectionString"
}

Write-Host ""
Write-Host "============================================" -ForegroundColor Cyan
Write-Host "DIAGNOSIS RESULT" -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""

if ($missingSettings.Count -eq 0) {
    Write-Host "✅ ALL SETTINGS ARE CONFIGURED!" -ForegroundColor Green
    Write-Host ""
    Write-Host "But you're still getting 500.30 error..." -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Let's check the logs for the actual error:" -ForegroundColor Cyan
    Write-Host ""
    
    Write-Host "Starting log stream (watch for errors)..." -ForegroundColor Yellow
    Write-Host "Press Ctrl+C to stop" -ForegroundColor Gray
    Write-Host ""
    
    az webapp log tail --name $appName --resource-group $resourceGroup
    
} else {
    Write-Host "❌ CONFIGURATION IS INCOMPLETE!" -ForegroundColor Red
    Write-Host ""
    Write-Host "Missing settings:" -ForegroundColor Yellow
    foreach ($setting in $missingSettings) {
        Write-Host "  - $setting" -ForegroundColor Red
    }
    Write-Host ""
    
    Write-Host "============================================" -ForegroundColor Yellow
    Write-Host "THIS IS WHY YOU'RE GETTING 500.30 ERROR!" -ForegroundColor Yellow
    Write-Host "============================================" -ForegroundColor Yellow
    Write-Host ""
    
    Write-Host "Your API cannot start because these settings are missing." -ForegroundColor White
    Write-Host "The app crashes immediately on startup." -ForegroundColor White
    Write-Host ""
    
    Write-Host "Would you like to FIX THIS NOW? (Y/N): " -ForegroundColor Green -NoNewline
    $fix = Read-Host
    
    if ($fix -eq 'Y' -or $fix -eq 'y') {
        Write-Host ""
        Write-Host "============================================" -ForegroundColor Green
        Write-Host "FIXING CONFIGURATION NOW..." -ForegroundColor Green
        Write-Host "============================================" -ForegroundColor Green
        Write-Host ""
        
        # Run the production setup script
        if (Test-Path ".\one-time-azure-setup-production.ps1") {
            Write-Host "Running production setup script..." -ForegroundColor Yellow
            & .\one-time-azure-setup-production.ps1
        } else {
            Write-Host "❌ Setup script not found!" -ForegroundColor Red
            Write-Host ""
            Write-Host "Please run this manually:" -ForegroundColor Yellow
            Write-Host "  .\one-time-azure-setup-production.ps1" -ForegroundColor White
        }
    } else {
        Write-Host ""
        Write-Host "To fix manually, run:" -ForegroundColor Cyan
        Write-Host "  .\one-time-azure-setup-production.ps1" -ForegroundColor White
        Write-Host ""
        Write-Host "This will:" -ForegroundColor Yellow
        Write-Host "  1. Generate JWT signing key" -ForegroundColor White
        Write-Host "  2. Configure all required settings" -ForegroundColor White
        Write-Host "  3. Set up database connection" -ForegroundColor White
        Write-Host "  4. Restart the API" -ForegroundColor White
        Write-Host ""
    }
}

Write-Host ""
Write-Host "============================================" -ForegroundColor Cyan
Write-Host "SUMMARY" -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""

if ($missingSettings.Count -gt 0) {
    Write-Host "❌ Configuration incomplete: $($missingSettings.Count) setting(s) missing" -ForegroundColor Red
    Write-Host "❌ API cannot start → 500.30 error" -ForegroundColor Red
    Write-Host ""
    Write-Host "✅ FIX: Run .\one-time-azure-setup-production.ps1" -ForegroundColor Green
} else {
    Write-Host "✅ Configuration looks complete" -ForegroundColor Green
    Write-Host "⚠️  But 500.30 still happening - check logs above" -ForegroundColor Yellow
}

Write-Host ""
