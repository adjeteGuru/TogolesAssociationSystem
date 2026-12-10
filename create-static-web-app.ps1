# Quick Script to Create Azure Static Web App matching existing configuration
# Based on: togolesesolidarityweb template

param(
    [Parameter(Mandatory=$false)]
    [string]$ResourceGroupName = "togosolidarity-rg",
    
    [Parameter(Mandatory=$false)]
    [string]$StaticWebAppName = "togosolidaritenewweb",
    
    [Parameter(Mandatory=$false)]
    [string]$Location = "eastasia"  # Same as existing app
)

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Create Azure Static Web App" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Configuration:" -ForegroundColor Yellow
Write-Host "  Name:           $StaticWebAppName" -ForegroundColor White
Write-Host "  Resource Group: $ResourceGroupName" -ForegroundColor White
Write-Host "  Location:       $Location" -ForegroundColor White
Write-Host "  SKU:            Free" -ForegroundColor White
Write-Host "  Deployment:     Azure DevOps (token-based)" -ForegroundColor White
Write-Host ""

# Confirm
$confirm = Read-Host "Create this Static Web App? (y/n)"
if ($confirm -ne "y") {
    Write-Host "Cancelled." -ForegroundColor Yellow
    exit 0
}

Write-Host ""
Write-Host "Creating Static Web App..." -ForegroundColor Yellow

# Create the Static Web App
# Note: No GitHub repo specified - will use deployment token for Azure DevOps
try {
    $result = az staticwebapp create `
        --name $StaticWebAppName `
        --resource-group $ResourceGroupName `
        --location $Location `
        --sku Free `
        --output json 2>&1
    
    if ($LASTEXITCODE -eq 0) {
        $swa = $result | ConvertFrom-Json
        Write-Host ""
        Write-Host "=========================================" -ForegroundColor Green
        Write-Host "[SUCCESS] Static Web App Created!" -ForegroundColor Green
        Write-Host "=========================================" -ForegroundColor Green
        Write-Host ""
        Write-Host "Details:" -ForegroundColor Cyan
        Write-Host "  Name:           $($swa.name)" -ForegroundColor White
        Write-Host "  Resource Group: $($swa.resourceGroup)" -ForegroundColor White
        Write-Host "  Location:       $($swa.location)" -ForegroundColor White
        Write-Host "  Default URL:    https://$($swa.defaultHostname)" -ForegroundColor Cyan
        Write-Host "  SKU:            $($swa.sku.name) ($($swa.sku.tier))" -ForegroundColor White
        Write-Host ""
        
        # Get deployment token
        Write-Host "Retrieving deployment token..." -ForegroundColor Yellow
        $token = az staticwebapp secrets list `
            --name $StaticWebAppName `
            --resource-group $ResourceGroupName `
            --query "properties.apiKey" `
            --output tsv
        
        if ($token) {
            Write-Host ""
            Write-Host "=========================================" -ForegroundColor Cyan
            Write-Host "DEPLOYMENT TOKEN" -ForegroundColor Cyan
            Write-Host "=========================================" -ForegroundColor Cyan
            Write-Host $token -ForegroundColor Yellow
            Write-Host "=========================================" -ForegroundColor Cyan
            Write-Host ""
            
            try {
                Set-Clipboard -Value $token
                Write-Host "[OK] Token copied to clipboard!" -ForegroundColor Green
            } catch {
                Write-Host "[WARN] Could not copy to clipboard" -ForegroundColor Yellow
            }
            
            Write-Host ""
            Write-Host "NEXT STEPS:" -ForegroundColor Cyan
            Write-Host "1. Go to Azure DevOps Pipelines" -ForegroundColor White
            Write-Host "2. Edit 'Publish Blazor WebAssembly' pipeline" -ForegroundColor White
            Write-Host "3. Add variable: AZURE_STATIC_WEB_APPS_API_TOKEN = (token above)" -ForegroundColor White
            Write-Host "4. Mark as secret!" -ForegroundColor White
            Write-Host "5. Save and run the pipeline" -ForegroundColor White
            Write-Host ""
        }
        
    } else {
        Write-Host ""
        Write-Host "[ERROR] Failed to create Static Web App" -ForegroundColor Red
        Write-Host $result -ForegroundColor Red
        Write-Host ""
        Write-Host "Common issues:" -ForegroundColor Yellow
        Write-Host "- Name already exists (try a different name)" -ForegroundColor White
        Write-Host "- Quota exceeded (check your subscription limits)" -ForegroundColor White
        Write-Host "- Resource group doesn't exist" -ForegroundColor White
        exit 1
    }
    
} catch {
    Write-Host ""
    Write-Host "[ERROR] Exception occurred:" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}
