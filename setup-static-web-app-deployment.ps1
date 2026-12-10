# Azure Static Web App Deployment Setup Script
# This script helps configure the Azure Static Web App deployment for togosolidaritenewweb

param(
    [Parameter(Mandatory=$false)]
    [string]$ResourceGroupName,

    [Parameter(Mandatory=$false)]
    [string]$StaticWebAppName = "togosolidaritenewweb"
)

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Azure Static Web App Deployment Setup" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

# Check if Azure CLI is installed
Write-Host "[Step 1/6] Checking Azure CLI installation..." -ForegroundColor Yellow
$azVersion = az version --output json 2>$null | ConvertFrom-Json
if (-not $azVersion) {
    Write-Host "[ERROR] Azure CLI is not installed!" -ForegroundColor Red
    Write-Host "        Install from: https://learn.microsoft.com/en-us/cli/azure/install-azure-cli" -ForegroundColor Red
    exit 1
}
Write-Host "        [OK] Azure CLI version: $($azVersion.'azure-cli')" -ForegroundColor Green
Write-Host ""

# Login to Azure
Write-Host "[Step 2/6] Checking Azure login status..." -ForegroundColor Yellow
$account = az account show 2>$null | ConvertFrom-Json
if (-not $account) {
    Write-Host "        [WARN] Not logged in. Logging in..." -ForegroundColor Yellow
    az login
    $account = az account show | ConvertFrom-Json
}
Write-Host "        [OK] Logged in as: $($account.user.name)" -ForegroundColor Green
Write-Host "        [OK] Subscription: $($account.name)" -ForegroundColor Green
Write-Host ""

# Get or prompt for resource group
if (-not $ResourceGroupName) {
    Write-Host "[Step 3/6] Select Resource Group" -ForegroundColor Yellow
    Write-Host "Available Resource Groups:" -ForegroundColor Cyan
    az group list --query '[].{Name:name, Location:location}' --output table
    Write-Host ""
    $ResourceGroupName = Read-Host "Enter Resource Group name (or press Enter for default: TogoSolidarity-RG)"
    if ([string]::IsNullOrWhiteSpace($ResourceGroupName)) {
        $ResourceGroupName = "TogoSolidarity-RG"
    }
}

# Check if resource group exists
Write-Host "[Step 4/6] Checking Resource Group: $ResourceGroupName..." -ForegroundColor Yellow
$rgExists = az group exists --name $ResourceGroupName
if ($rgExists -eq "false") {
    Write-Host "        [WARN] Resource Group doesn't exist. Creating..." -ForegroundColor Yellow
    az group create --name $ResourceGroupName --location centralindia
    Write-Host "        [OK] Resource Group created" -ForegroundColor Green
} else {
    Write-Host "        [OK] Resource Group exists" -ForegroundColor Green
}
Write-Host ""

# Check if Static Web App exists
Write-Host "[Step 5/6] Checking Static Web App: $StaticWebAppName..." -ForegroundColor Yellow
$swa = az staticwebapp show --name $StaticWebAppName --resource-group $ResourceGroupName 2>$null | ConvertFrom-Json
if (-not $swa) {
    Write-Host "        [ERROR] Static Web App doesn't exist!" -ForegroundColor Red
    Write-Host ""
    Write-Host "To create the Static Web App, you have two options:" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Option 1: Azure Portal (Recommended)" -ForegroundColor Cyan
    Write-Host "  1. Go to https://portal.azure.com" -ForegroundColor White
    Write-Host "  2. Click '+ Create a resource'" -ForegroundColor White
    Write-Host "  3. Search for 'Static Web App'" -ForegroundColor White
    Write-Host "  4. Configure:" -ForegroundColor White
    Write-Host "     - Name: $StaticWebAppName" -ForegroundColor White
    Write-Host "     - Resource Group: $ResourceGroupName" -ForegroundColor White
    Write-Host "     - Region: East Asia (same as existing app)" -ForegroundColor White
    Write-Host "     - Deployment source: Other (for Azure DevOps)" -ForegroundColor White
    Write-Host "     - Plan: Free" -ForegroundColor White
    Write-Host ""
    Write-Host "Option 2: Azure CLI (Automated)" -ForegroundColor Cyan
    Write-Host "  This will create a Static Web App matching your existing configuration:" -ForegroundColor White
    Write-Host "  - Location: East Asia" -ForegroundColor Gray
    Write-Host "  - SKU: Free" -ForegroundColor Gray
    Write-Host "  - Deployment: Azure DevOps (manual token-based)" -ForegroundColor Gray
    Write-Host ""

    $create = Read-Host "Create it now using Azure CLI? (y/n)"
    if ($create -eq "y") {
        Write-Host "Creating Static Web App..." -ForegroundColor Yellow
        Write-Host "Configuration: Location=eastasia, SKU=Free, ResourceGroup=$ResourceGroupName" -ForegroundColor Gray

        # Create with same settings as existing app but for Azure DevOps deployment
        az staticwebapp create `
            --name $StaticWebAppName `
            --resource-group $ResourceGroupName `
            --location eastasia `
            --sku Free

        $swa = az staticwebapp show --name $StaticWebAppName --resource-group $ResourceGroupName 2>$null | ConvertFrom-Json
        if ($swa) {
            Write-Host "        [OK] Static Web App created successfully!" -ForegroundColor Green
            Write-Host "        Default URL: https://$($swa.defaultHostname)" -ForegroundColor Cyan
        } else {
            Write-Host "        [ERROR] Failed to create Static Web App" -ForegroundColor Red
            Write-Host "        Try creating it manually in Azure Portal" -ForegroundColor Yellow
            exit 1
        }
    } else {
        Write-Host "Please create the Static Web App manually and re-run this script." -ForegroundColor Yellow
        exit 0
    }
} else {
    Write-Host "        [OK] Static Web App exists" -ForegroundColor Green
    Write-Host "        URL: https://$($swa.defaultHostname)" -ForegroundColor White
}
Write-Host ""

# Get deployment token
Write-Host "[Step 6/6] Retrieving deployment token..." -ForegroundColor Yellow
$deploymentToken = az staticwebapp secrets list --name $StaticWebAppName --resource-group $ResourceGroupName --query "properties.apiKey" --output tsv

if ($deploymentToken) {
    Write-Host "        [OK] Deployment token retrieved successfully!" -ForegroundColor Green
    Write-Host ""
    Write-Host "=========================================" -ForegroundColor Cyan
    Write-Host "DEPLOYMENT TOKEN (copy this):" -ForegroundColor Cyan
    Write-Host "=========================================" -ForegroundColor Cyan
    Write-Host $deploymentToken -ForegroundColor Yellow
    Write-Host "=========================================" -ForegroundColor Cyan
    Write-Host ""

    # Copy to clipboard if available
    try {
        Set-Clipboard -Value $deploymentToken
        Write-Host "[OK] Token copied to clipboard!" -ForegroundColor Green
    } catch {
        Write-Host "[WARN] Could not copy to clipboard automatically" -ForegroundColor Yellow
    }
    Write-Host ""

    Write-Host "=========================================" -ForegroundColor Cyan
    Write-Host "NEXT STEPS:" -ForegroundColor Cyan
    Write-Host "=========================================" -ForegroundColor Cyan
    Write-Host "1. Go to Azure DevOps:" -ForegroundColor White
    Write-Host "   https://dev.azure.com/AdjeteCloudSolution/TogoSolidarity/_build" -ForegroundColor Gray
    Write-Host ""
    Write-Host "2. Navigate to: Pipelines > Select 'Publish Blazor WebAssembly'" -ForegroundColor White
    Write-Host ""
    Write-Host "3. Click: Edit > Variables (three dots)" -ForegroundColor White
    Write-Host ""
    Write-Host "4. Add new variable:" -ForegroundColor White
    Write-Host "   Name:  AZURE_STATIC_WEB_APPS_API_TOKEN" -ForegroundColor Gray
    Write-Host "   Value: (paste the token above)" -ForegroundColor Gray
    Write-Host "   [X] Keep this value secret: CHECKED" -ForegroundColor Gray
    Write-Host ""
    Write-Host "5. Click OK > Save" -ForegroundColor White
    Write-Host ""
    Write-Host "6. Commit and push your code to trigger deployment" -ForegroundColor White
    Write-Host ""
    Write-Host "=========================================" -ForegroundColor Cyan
    Write-Host ""

    # Show Static Web App details
    Write-Host "Static Web App Details:" -ForegroundColor Cyan
    Write-Host "=========================================" -ForegroundColor Cyan
    Write-Host "Name:           $($swa.name)" -ForegroundColor White
    Write-Host "Resource Group: $($swa.resourceGroup)" -ForegroundColor White
    Write-Host "Location:       $($swa.location)" -ForegroundColor White
    Write-Host "URL:            https://$($swa.defaultHostname)" -ForegroundColor White
    Write-Host "SKU:            $($swa.sku.name) ($($swa.sku.tier))" -ForegroundColor White
    Write-Host "=========================================" -ForegroundColor Cyan
    Write-Host ""

} else {
    Write-Host "        [ERROR] Failed to retrieve deployment token" -ForegroundColor Red
    exit 1
}

Write-Host "[SUCCESS] Setup complete! Follow the next steps above." -ForegroundColor Green
Write-Host ""

# Ask if user wants to open Azure DevOps
$openDevOps = Read-Host "Open Azure DevOps Pipelines in browser? (y/n)"
if ($openDevOps -eq "y") {
    Start-Process "https://dev.azure.com/AdjeteCloudSolution/TogoSolidarity/_build"
}
