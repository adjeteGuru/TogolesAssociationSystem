# Azure Static Web Apps - Verification and Setup Script
# This script helps verify your Static Web App configuration and get the deployment token

param(
    [Parameter(Mandatory=$false)]
    [string]$ResourceGroupName = "",
    
    [Parameter(Mandatory=$false)]
    [string]$StaticWebAppName = "togolesesolidarity"
)

Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "Azure Static Web Apps Setup Helper" -ForegroundColor Cyan
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host ""

# Check if Azure CLI is installed
Write-Host "Checking Azure CLI installation..." -ForegroundColor Yellow
$azVersion = az version 2>$null
if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Azure CLI is not installed." -ForegroundColor Red
    Write-Host "Please install from: https://aka.ms/installazurecliwindows" -ForegroundColor Yellow
    exit 1
}
Write-Host "✅ Azure CLI is installed" -ForegroundColor Green
Write-Host ""

# Check if logged in
Write-Host "Checking Azure login status..." -ForegroundColor Yellow
$account = az account show 2>$null
if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Not logged in to Azure" -ForegroundColor Red
    Write-Host "Attempting to log in..." -ForegroundColor Yellow
    az login
    if ($LASTEXITCODE -ne 0) {
        Write-Host "❌ Login failed" -ForegroundColor Red
        exit 1
    }
}

$accountInfo = az account show | ConvertFrom-Json
Write-Host "✅ Logged in as: $($accountInfo.user.name)" -ForegroundColor Green
Write-Host "   Subscription: $($accountInfo.name)" -ForegroundColor Gray
Write-Host ""

# List all Static Web Apps
Write-Host "Searching for Static Web Apps..." -ForegroundColor Yellow
$staticApps = az staticwebapp list | ConvertFrom-Json

if ($staticApps.Count -eq 0) {
    Write-Host "❌ No Static Web Apps found in your subscription" -ForegroundColor Red
    Write-Host ""
    Write-Host "Would you like to create one? (Y/N): " -ForegroundColor Yellow -NoNewline
    $create = Read-Host
    
    if ($create -eq 'Y' -or $create -eq 'y') {
        Write-Host ""
        Write-Host "Creating Static Web App..." -ForegroundColor Yellow
        Write-Host "Please provide the following information:" -ForegroundColor Cyan
        
        if ([string]::IsNullOrEmpty($ResourceGroupName)) {
            Write-Host "Resource Group Name: " -ForegroundColor Yellow -NoNewline
            $ResourceGroupName = Read-Host
        }
        
        Write-Host ""
        Write-Host "Available locations:" -ForegroundColor Cyan
        Write-Host "  - centralindia" -ForegroundColor Gray
        Write-Host "  - eastasia" -ForegroundColor Gray
        Write-Host "  - eastus2" -ForegroundColor Gray
        Write-Host "  - westeurope" -ForegroundColor Gray
        Write-Host "  - westus2" -ForegroundColor Gray
        Write-Host "Location (default: centralindia): " -ForegroundColor Yellow -NoNewline
        $location = Read-Host
        if ([string]::IsNullOrEmpty($location)) {
            $location = "centralindia"
        }
        
        Write-Host ""
        Write-Host "Creating Static Web App '$StaticWebAppName' in resource group '$ResourceGroupName'..." -ForegroundColor Yellow
        
        $createResult = az staticwebapp create `
            --name $StaticWebAppName `
            --resource-group $ResourceGroupName `
            --location $location `
            --sku Free `
            2>&1
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host "✅ Static Web App created successfully!" -ForegroundColor Green
        } else {
            Write-Host "❌ Failed to create Static Web App" -ForegroundColor Red
            Write-Host $createResult -ForegroundColor Red
            exit 1
        }
    } else {
        Write-Host "Exiting. Please create a Static Web App manually in Azure Portal." -ForegroundColor Yellow
        Write-Host "Visit: https://portal.azure.com/#create/Microsoft.StaticApp" -ForegroundColor Cyan
        exit 0
    }
    
    # Refresh the list
    $staticApps = az staticwebapp list | ConvertFrom-Json
}

Write-Host "✅ Found $($staticApps.Count) Static Web App(s):" -ForegroundColor Green
Write-Host ""

# Display all Static Web Apps
for ($i = 0; $i -lt $staticApps.Count; $i++) {
    $app = $staticApps[$i]
    Write-Host "[$($i + 1)] Name: $($app.name)" -ForegroundColor Cyan
    Write-Host "    Resource Group: $($app.resourceGroup)" -ForegroundColor Gray
    Write-Host "    Location: $($app.location)" -ForegroundColor Gray
    Write-Host "    URL: https://$($app.defaultHostname)" -ForegroundColor Gray
    Write-Host ""
}

# Select Static Web App
$selectedApp = $null
if ($staticApps.Count -eq 1) {
    $selectedApp = $staticApps[0]
    Write-Host "Using: $($selectedApp.name)" -ForegroundColor Yellow
} else {
    # Find by name
    $selectedApp = $staticApps | Where-Object { $_.name -eq $StaticWebAppName }
    
    if ($null -eq $selectedApp) {
        Write-Host "Enter the number of the Static Web App to use (1-$($staticApps.Count)): " -ForegroundColor Yellow -NoNewline
        $selection = Read-Host
        $index = [int]$selection - 1
        
        if ($index -ge 0 -and $index -lt $staticApps.Count) {
            $selectedApp = $staticApps[$index]
        } else {
            Write-Host "❌ Invalid selection" -ForegroundColor Red
            exit 1
        }
    }
}

Write-Host ""
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "Selected Static Web App Details" -ForegroundColor Cyan
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "Name:           $($selectedApp.name)" -ForegroundColor White
Write-Host "Resource Group: $($selectedApp.resourceGroup)" -ForegroundColor White
Write-Host "Location:       $($selectedApp.location)" -ForegroundColor White
Write-Host "URL:            https://$($selectedApp.defaultHostname)" -ForegroundColor Green
Write-Host ""

# Get deployment token
Write-Host "Retrieving deployment token..." -ForegroundColor Yellow
$secrets = az staticwebapp secrets list `
    --name $selectedApp.name `
    --resource-group $selectedApp.resourceGroup | ConvertFrom-Json

$deploymentToken = $secrets.properties.apiKey

if ([string]::IsNullOrEmpty($deploymentToken)) {
    Write-Host "❌ Failed to retrieve deployment token" -ForegroundColor Red
    exit 1
}

Write-Host "✅ Deployment token retrieved successfully!" -ForegroundColor Green
Write-Host ""
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "GitHub Secret Configuration" -ForegroundColor Cyan
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "1. Go to: https://github.com/adjeteGuru/TogolesAssociationSystem/settings/secrets/actions" -ForegroundColor Yellow
Write-Host ""
Write-Host "2. Click 'New repository secret' or update existing:" -ForegroundColor Yellow
Write-Host "   Name:  AZURE_STATIC_WEB_APPS_API_TOKEN" -ForegroundColor Cyan
Write-Host ""
Write-Host "3. Paste this value:" -ForegroundColor Yellow
Write-Host ""
Write-Host $deploymentToken -ForegroundColor Green
Write-Host ""
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host ""

# Copy to clipboard if possible
try {
    Set-Clipboard -Value $deploymentToken
    Write-Host "✅ Deployment token copied to clipboard!" -ForegroundColor Green
    Write-Host ""
} catch {
    Write-Host "⚠️  Could not copy to clipboard. Please copy manually from above." -ForegroundColor Yellow
    Write-Host ""
}

# Show CORS configuration
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "Next Steps: Update API CORS Policy" -ForegroundColor Cyan
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Add this URL to your API's CORS policy in Program.cs:" -ForegroundColor Yellow
Write-Host ""
Write-Host "https://$($selectedApp.defaultHostname)" -ForegroundColor Green
Write-Host ""
Write-Host "Example:" -ForegroundColor Gray
Write-Host 'policy.WithOrigins(' -ForegroundColor Gray
Write-Host '    "https://localhost:7214",' -ForegroundColor Gray
Write-Host "    `"https://$($selectedApp.defaultHostname)`"  // Add this line" -ForegroundColor Green
Write-Host ')' -ForegroundColor Gray
Write-Host ""

Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "✅ Setup Complete!" -ForegroundColor Green
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Test your deployment by running the GitHub Actions workflow:" -ForegroundColor Yellow
Write-Host "https://github.com/adjeteGuru/TogolesAssociationSystem/actions/workflows/deploy-blazor.yml" -ForegroundColor Cyan
Write-Host ""

# Save details to file
$outputFile = "azure-static-web-app-details.txt"
@"
Azure Static Web App Details
Generated: $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")

Name:           $($selectedApp.name)
Resource Group: $($selectedApp.resourceGroup)
Location:       $($selectedApp.location)
URL:            https://$($selectedApp.defaultHostname)

GitHub Secret Configuration:
Name:  AZURE_STATIC_WEB_APPS_API_TOKEN
Value: $deploymentToken

CORS Configuration (add to API Program.cs):
https://$($selectedApp.defaultHostname)

GitHub Actions Workflow:
https://github.com/adjeteGuru/TogolesAssociationSystem/actions/workflows/deploy-blazor.yml
"@ | Out-File -FilePath $outputFile -Encoding UTF8

Write-Host "📝 Details saved to: $outputFile" -ForegroundColor Cyan
Write-Host ""
