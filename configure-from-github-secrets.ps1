# Configure Azure from GitHub Secrets
# This script reads values from GitHub and configures Azure App Service

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Configure Azure from GitHub Secrets" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

$appName = "togolesesolidarityapi"
$resourceGroup = "togosolidarity-rg"

Write-Host "⚠️  GitHub Secrets are only accessible in workflows!" -ForegroundColor Yellow
Write-Host "This script will help you manually configure Azure with the same values." -ForegroundColor White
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

Write-Host "I see you have these GitHub Secrets configured:" -ForegroundColor Cyan
Write-Host "  - AZUREAD_AUDIENCE" -ForegroundColor White
Write-Host "  - AZUREAD_ISSUER" -ForegroundColor White
Write-Host "  - CONNECTIONSTRINGS_WEBCONNECTIONSTRING" -ForegroundColor White
Write-Host "  - STRIPE_PUBLISHABLEKEY" -ForegroundColor White
Write-Host "  - STRIPE_SECRETKEY" -ForegroundColor White
Write-Host "  - STRIPE_WEBHOOKSECRET" -ForegroundColor White
Write-Host ""

Write-Host "These need to be configured in Azure App Service Configuration." -ForegroundColor Yellow
Write-Host "You can either:" -ForegroundColor White
Write-Host "  1. Use the updated workflow (recommended - automated)" -ForegroundColor White
Write-Host "  2. Enter values manually now (this script)" -ForegroundColor White
Write-Host "  3. Configure in Azure Portal (GUI)" -ForegroundColor White
Write-Host ""

Write-Host "Which option? (1/2/3): " -ForegroundColor Yellow -NoNewline
$choice = Read-Host

switch ($choice) {
    "1" {
        Write-Host ""
        Write-Host "✅ Using workflow approach" -ForegroundColor Green
        Write-Host ""
        Write-Host "The workflow has been updated!" -ForegroundColor Cyan
        Write-Host ""
        Write-Host "Next steps:" -ForegroundColor White
        Write-Host "1. Generate JWT signing key (see below)" -ForegroundColor White
        Write-Host "2. Add JWT_SIGNING_KEY to GitHub Secrets" -ForegroundColor White
        Write-Host "3. Commit the updated workflow" -ForegroundColor White
        Write-Host "4. Push to trigger deployment" -ForegroundColor White
        Write-Host ""
        
        Write-Host "Generate JWT signing key now? (Y/N): " -ForegroundColor Yellow -NoNewline
        $gen = Read-Host
        
        if ($gen -eq 'Y' -or $gen -eq 'y') {
            $bytes = New-Object byte[] 32
            [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
            $key = [Convert]::ToBase64String($bytes)
            
            Write-Host ""
            Write-Host "✅ Generated JWT signing key:" -ForegroundColor Green
            Write-Host $key -ForegroundColor White
            Write-Host ""
            Write-Host "Add this to GitHub Secrets:" -ForegroundColor Cyan
            Write-Host "  Name:  JWT_SIGNING_KEY" -ForegroundColor White
            Write-Host "  Value: (copy the key above)" -ForegroundColor White
            Write-Host ""
            Write-Host "URL: https://github.com/adjeteGuru/TogolesAssociationSystem/settings/secrets/actions" -ForegroundColor Gray
            
            try {
                Set-Clipboard -Value $key
                Write-Host "✅ Copied to clipboard!" -ForegroundColor Green
            } catch {}
        }
    }
    
    "2" {
        Write-Host ""
        Write-Host "Manual Configuration" -ForegroundColor Cyan
        Write-Host "Enter the values from your GitHub Secrets:" -ForegroundColor White
        Write-Host ""
        
        Write-Host "Azure AD Audience: " -ForegroundColor Yellow -NoNewline
        $audience = Read-Host
        
        Write-Host "Azure AD Issuer: " -ForegroundColor Yellow -NoNewline
        $issuer = Read-Host
        
        Write-Host "Connection String: " -ForegroundColor Yellow -NoNewline
        $connString = Read-Host
        
        Write-Host "Stripe Publishable Key: " -ForegroundColor Yellow -NoNewline
        $stripePublic = Read-Host
        
        Write-Host "Stripe Secret Key: " -ForegroundColor Yellow -NoNewline
        $stripeSecret = Read-Host
        
        Write-Host "Stripe Webhook Secret: " -ForegroundColor Yellow -NoNewline
        $stripeWebhook = Read-Host
        
        Write-Host "JWT Signing Key (leave empty to generate): " -ForegroundColor Yellow -NoNewline
        $jwtKey = Read-Host
        
        if ([string]::IsNullOrWhiteSpace($jwtKey)) {
            $bytes = New-Object byte[] 32
            [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
            $jwtKey = [Convert]::ToBase64String($bytes)
            Write-Host "✅ Generated: $jwtKey" -ForegroundColor Green
        }
        
        Write-Host ""
        Write-Host "Configuring Azure..." -ForegroundColor Yellow
        
        # App Settings
        az webapp config appsettings set `
            --name $appName `
            --resource-group $resourceGroup `
            --settings `
                "AzureAd__Audience=$audience" `
                "AzureAd__Issuer=$issuer" `
                "Stripe__PublishableKey=$stripePublic" `
                "Stripe__SecretKey=$stripeSecret" `
                "Stripe__WebhookSecret=$stripeWebhook" `
                "signingkey-secret=$jwtKey" `
                "ASPNETCORE_ENVIRONMENT=Production"
        
        # Connection String
        az webapp config connection-string set `
            --name $appName `
            --resource-group $resourceGroup `
            --connection-string-type SQLServer `
            --settings "WebConnectionString=$connString"
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host "✅ Configuration complete!" -ForegroundColor Green
            Write-Host ""
            Write-Host "Restarting app..." -ForegroundColor Yellow
            az webapp restart --name $appName --resource-group $resourceGroup
            Write-Host "✅ Done!" -ForegroundColor Green
        }
    }
    
    "3" {
        Write-Host ""
        Write-Host "Azure Portal Configuration" -ForegroundColor Cyan
        Write-Host ""
        Write-Host "1. Open Azure Portal: https://portal.azure.com" -ForegroundColor White
        Write-Host "2. Go to: App Services → togolesesolidarityapi" -ForegroundColor White
        Write-Host "3. Configuration → Application settings" -ForegroundColor White
        Write-Host ""
        Write-Host "Add these settings:" -ForegroundColor Cyan
        Write-Host "  - AzureAd__Audience: (from GitHub Secret AZUREAD_AUDIENCE)" -ForegroundColor Gray
        Write-Host "  - AzureAd__Issuer: (from GitHub Secret AZUREAD_ISSUER)" -ForegroundColor Gray
        Write-Host "  - Stripe__PublishableKey: (from STRIPE_PUBLISHABLEKEY)" -ForegroundColor Gray
        Write-Host "  - Stripe__SecretKey: (from STRIPE_SECRETKEY)" -ForegroundColor Gray
        Write-Host "  - Stripe__WebhookSecret: (from STRIPE_WEBHOOKSECRET)" -ForegroundColor Gray
        Write-Host "  - signingkey-secret: (generate new or use existing)" -ForegroundColor Gray
        Write-Host ""
        Write-Host "4. Configuration → Connection strings" -ForegroundColor White
        Write-Host "  - WebConnectionString: (from CONNECTIONSTRINGS_WEBCONNECTIONSTRING)" -ForegroundColor Gray
        Write-Host ""
        
        Write-Host "Open Azure Portal? (Y/N): " -ForegroundColor Yellow -NoNewline
        $open = Read-Host
        if ($open -eq 'Y' -or $open -eq 'y') {
            Start-Process "https://portal.azure.com/#@/resource/subscriptions//resourceGroups/$resourceGroup/providers/Microsoft.Web/sites/$appName/configuration"
        }
    }
}

Write-Host ""
Write-Host "Done!" -ForegroundColor Green
