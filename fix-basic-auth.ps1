# Quick Fix for "Basic Authentication is Disabled"
# This script helps you choose and implement the solution

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Fix Basic Authentication Disabled" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

Write-Host "Problem: Cannot download publish profile because basic auth is disabled" -ForegroundColor Yellow
Write-Host ""

Write-Host "Choose your solution:" -ForegroundColor Cyan
Write-Host ""
Write-Host "1. Enable Basic Auth (if you have permissions)" -ForegroundColor White
Write-Host "   - Quickest solution" -ForegroundColor Gray
Write-Host "   - Requires App Service Contributor access" -ForegroundColor Gray
Write-Host ""
Write-Host "2. Setup Service Principal" -ForegroundColor White
Write-Host "   - More secure" -ForegroundColor Gray
Write-Host "   - Requires Subscription Contributor access" -ForegroundColor Gray
Write-Host "   - Your workflow already supports this!" -ForegroundColor Green
Write-Host ""
Write-Host "3. Show full documentation" -ForegroundColor White
Write-Host ""
Write-Host "Enter choice (1, 2, or 3): " -ForegroundColor Yellow -NoNewline
$choice = Read-Host

Write-Host ""

switch ($choice) {
    "1" {
        Write-Host "=========================================" -ForegroundColor Cyan
        Write-Host "Option 1: Enable Basic Auth" -ForegroundColor Cyan
        Write-Host "=========================================" -ForegroundColor Cyan
        Write-Host ""
        
        Write-Host "Attempting to enable basic auth..." -ForegroundColor Yellow
        Write-Host ""
        
        # Check if Azure CLI is available
        try {
            az version > $null 2>&1
        } catch {
            Write-Host "❌ Azure CLI not found" -ForegroundColor Red
            Write-Host ""
            Write-Host "Options:" -ForegroundColor Yellow
            Write-Host "1. Install Azure CLI: https://aka.ms/installazurecliwindows" -ForegroundColor White
            Write-Host "2. Enable manually in Azure Portal (see .github\ENABLE_BASIC_AUTH.md)" -ForegroundColor White
            exit 1
        }
        
        # Login check
        Write-Host "Checking Azure login..." -ForegroundColor Yellow
        $account = az account show 2>$null
        
        if ($LASTEXITCODE -ne 0) {
            Write-Host "Not logged in. Logging in..." -ForegroundColor Yellow
            az login
        } else {
            $accountInfo = $account | ConvertFrom-Json
            Write-Host "✅ Logged in as: $($accountInfo.user.name)" -ForegroundColor Green
        }
        
        Write-Host ""
        Write-Host "Attempting to enable SCM basic auth..." -ForegroundColor Yellow
        
        $result = az resource update `
            --resource-group togosolidarity-rg `
            --name scm `
            --namespace Microsoft.Web `
            --resource-type basicPublishingCredentialsPolicies `
            --parent sites/togolesesolidarityapi `
            --set properties.allow=true 2>&1
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host "✅ Basic auth enabled successfully!" -ForegroundColor Green
            Write-Host ""
            Write-Host "Next steps:" -ForegroundColor Cyan
            Write-Host "1. Go to Azure Portal" -ForegroundColor White
            Write-Host "2. Navigate to togolesesolidarityapi" -ForegroundColor White
            Write-Host "3. Click 'Get publish profile'" -ForegroundColor White
            Write-Host "4. Download should work now!" -ForegroundColor Green
            Write-Host ""
            Write-Host "5. Add to GitHub Secrets:" -ForegroundColor White
            Write-Host "   - Name: AZURE_API_PUBLISH_PROFILE" -ForegroundColor Gray
            Write-Host "   - Value: Paste the XML content" -ForegroundColor Gray
            Write-Host ""
            Write-Host "Open Azure Portal now? (Y/N): " -ForegroundColor Yellow -NoNewline
            $open = Read-Host
            if ($open -eq 'Y' -or $open -eq 'y') {
                Start-Process "https://portal.azure.com/#@/resource/subscriptions//resourceGroups/togosolidarity-rg/providers/Microsoft.Web/sites/togolesesolidarityapi/appServices"
            }
        } else {
            Write-Host "❌ Failed to enable basic auth" -ForegroundColor Red
            Write-Host ""
            Write-Host "Error:" -ForegroundColor Yellow
            Write-Host $result -ForegroundColor Gray
            Write-Host ""
            Write-Host "You might not have sufficient permissions." -ForegroundColor Yellow
            Write-Host "Try Option 2 (Service Principal) or contact your Azure admin." -ForegroundColor Yellow
        }
    }
    
    "2" {
        Write-Host "=========================================" -ForegroundColor Cyan
        Write-Host "Option 2: Setup Service Principal" -ForegroundColor Cyan
        Write-Host "=========================================" -ForegroundColor Cyan
        Write-Host ""
        
        # Check Azure CLI
        try {
            az version > $null 2>&1
        } catch {
            Write-Host "❌ Azure CLI not found" -ForegroundColor Red
            Write-Host "Install from: https://aka.ms/installazurecliwindows" -ForegroundColor Yellow
            exit 1
        }
        
        # Login check
        $account = az account show 2>$null | ConvertFrom-Json
        if (!$account) {
            az login
            $account = az account show | ConvertFrom-Json
        }
        
        Write-Host "✅ Logged in as: $($account.user.name)" -ForegroundColor Green
        Write-Host "Subscription: $($account.name)" -ForegroundColor Gray
        Write-Host ""
        
        $subId = $account.id
        
        Write-Host "Creating service principal..." -ForegroundColor Yellow
        Write-Host ""
        
        $sp = az ad sp create-for-rbac `
            --name "GitHubActions-TogoleseSolidarity" `
            --role Contributor `
            --scopes "/subscriptions/$subId/resourceGroups/togosolidarity-rg" `
            --sdk-auth
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host "=========================================" -ForegroundColor Green
            Write-Host "✅ Service Principal Created!" -ForegroundColor Green
            Write-Host "=========================================" -ForegroundColor Green
            Write-Host ""
            Write-Host "Copy this JSON and add to GitHub Secrets:" -ForegroundColor Cyan
            Write-Host ""
            Write-Host $sp -ForegroundColor White
            Write-Host ""
            Write-Host "Steps:" -ForegroundColor Cyan
            Write-Host "1. Copy the JSON above (select all, Ctrl+C)" -ForegroundColor White
            Write-Host "2. Go to: https://github.com/adjeteGuru/TogolesAssociationSystem/settings/secrets/actions" -ForegroundColor White
            Write-Host "3. Click 'New repository secret'" -ForegroundColor White
            Write-Host "4. Name: AZURE_CREDENTIALS" -ForegroundColor White
            Write-Host "5. Value: Paste the JSON" -ForegroundColor White
            Write-Host "6. Click 'Add secret'" -ForegroundColor White
            Write-Host ""
            Write-Host "Your workflow already uses AZURE_CREDENTIALS, so it will work immediately!" -ForegroundColor Green
            Write-Host ""
            
            # Copy to clipboard
            try {
                Set-Clipboard -Value $sp
                Write-Host "✅ JSON copied to clipboard!" -ForegroundColor Green
            } catch {
                Write-Host "⚠️  Could not copy to clipboard, please copy manually" -ForegroundColor Yellow
            }
            
            Write-Host ""
            Write-Host "Open GitHub Secrets page? (Y/N): " -ForegroundColor Yellow -NoNewline
            $open = Read-Host
            if ($open -eq 'Y' -or $open -eq 'y') {
                Start-Process "https://github.com/adjeteGuru/TogolesAssociationSystem/settings/secrets/actions"
            }
        } else {
            Write-Host "❌ Failed to create service principal" -ForegroundColor Red
            Write-Host ""
            Write-Host "You might need Subscription Contributor access." -ForegroundColor Yellow
            Write-Host "Contact your Azure administrator for help." -ForegroundColor Yellow
        }
    }
    
    "3" {
        Write-Host "Opening documentation..." -ForegroundColor Yellow
        Write-Host ""
        Write-Host "Available guides:" -ForegroundColor Cyan
        Write-Host "1. .github\BASIC_AUTH_DISABLED_SOLUTION.md - Decision guide" -ForegroundColor White
        Write-Host "2. .github\ENABLE_BASIC_AUTH.md - Enable basic auth" -ForegroundColor White
        Write-Host "3. .github\SETUP_SERVICE_PRINCIPAL.md - Service principal setup" -ForegroundColor White
        Write-Host ""
        
        # Open the decision guide
        if (Test-Path ".github\BASIC_AUTH_DISABLED_SOLUTION.md") {
            Start-Process ".github\BASIC_AUTH_DISABLED_SOLUTION.md"
        }
    }
    
    default {
        Write-Host "Invalid choice. Please run again and choose 1, 2, or 3." -ForegroundColor Red
    }
}

Write-Host ""
