# Quick Alternative: Manually Configure Azure App Service Settings
# Use this if you can't grant service connection permissions immediately

$appServiceName = "togosolidariteapi"
$resourceGroup = "TogoSolidarity-RG"  # Update if different

Write-Host "🔧 Manually Configuring Azure App Service Settings..." -ForegroundColor Cyan
Write-Host ""
Write-Host "This script will configure your App Service with production settings from your Variable Group" -ForegroundColor Yellow
Write-Host "You need to be logged in with sufficient Azure permissions" -ForegroundColor Yellow
Write-Host ""

# Check if logged in
$account = az account show 2>$null
if (-not $account) {
    Write-Host "You're not logged in to Azure. Running 'az login'..." -ForegroundColor Red
    az login
}

Write-Host "✓ Logged in to Azure" -ForegroundColor Green
Write-Host ""

# Set ASPNETCORE_ENVIRONMENT
Write-Host "1. Setting Environment to Production..." -ForegroundColor Cyan
az webapp config appsettings set `
    --name $appServiceName `
    --resource-group $resourceGroup `
    --settings ASPNETCORE_ENVIRONMENT="Production"

# Application Insights - UPDATE WITH YOUR VALUE FROM VARIABLE GROUP
Write-Host "2. Configuring Application Insights..." -ForegroundColor Cyan
$appInsightsConnectionString = Read-Host "Enter ApplicationInsightsConnectionString from your Variable Group"
az webapp config appsettings set `
    --name $appServiceName `
    --resource-group $resourceGroup `
    --settings ApplicationInsightsConnectionString="$appInsightsConnectionString"

# JWT Signing Key - UPDATE WITH YOUR VALUE FROM VARIABLE GROUP
Write-Host "3. Configuring JWT Signing Key..." -ForegroundColor Cyan
$signingKey = Read-Host "Enter SigningkeySecret from your Variable Group (will be hidden)" -AsSecureString
$signingKeyPlain = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($signingKey))
az webapp config appsettings set `
    --name $appServiceName `
    --resource-group $resourceGroup `
    --settings SigningkeySecret="$signingKeyPlain"

# Stripe Settings
Write-Host "4. Configuring Stripe Settings..." -ForegroundColor Cyan
$stripePublishable = Read-Host "Enter Stripe_PublishableKey from your Variable Group"
$stripeSecret = Read-Host "Enter Stripe_SecretKey from your Variable Group (will be hidden)" -AsSecureString
$stripeSecretPlain = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($stripeSecret))
$stripeWebhook = Read-Host "Enter Stripe_WebhookSecret from your Variable Group (will be hidden)" -AsSecureString
$stripeWebhookPlain = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($stripeWebhook))

az webapp config appsettings set `
    --name $appServiceName `
    --resource-group $resourceGroup `
    --settings `
        Stripe__PublishableKey="$stripePublishable" `
        Stripe__SecretKey="$stripeSecretPlain" `
        Stripe__WebhookSecret="$stripeWebhookPlain"

# Key Vault
Write-Host "5. Configuring Key Vault..." -ForegroundColor Cyan
$keyVaultUri = Read-Host "Enter KeyVault_VaultUri from your Variable Group"
az webapp config appsettings set `
    --name $appServiceName `
    --resource-group $resourceGroup `
    --settings KeyVault__VaultUri="$keyVaultUri"

# Database Connection String
Write-Host "6. Configuring Database Connection String..." -ForegroundColor Cyan
$dbConnectionString = Read-Host "Enter WebConnectionString from your Variable Group (will be hidden)" -AsSecureString
$dbConnectionStringPlain = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($dbConnectionString))

az webapp config connection-string set `
    --name $appServiceName `
    --resource-group $resourceGroup `
    --connection-string-type SQLAzure `
    --settings WebConnectionString="$dbConnectionStringPlain"

Write-Host "`n✓ Configuration Complete!" -ForegroundColor Green
Write-Host ""
Write-Host "Now you can simplify your pipeline to skip the AzureAppServiceSettings task" -ForegroundColor Yellow
Write-Host "The settings are already configured in Azure" -ForegroundColor Yellow
