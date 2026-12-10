# Check Azure App Service Environment Configuration
$appServiceName = "togosolidariteapi"
$resourceGroup = "TogoSolidarity-RG"  # Update with your actual resource group

Write-Host "Checking environment for: $appServiceName" -ForegroundColor Cyan

try {
    # Get the ASPNETCORE_ENVIRONMENT setting
    $env = az webapp config appsettings list `
        --name $appServiceName `
        --resource-group $resourceGroup `
        --query "[?name=='ASPNETCORE_ENVIRONMENT'].value" `
        --output tsv

    if ($env) {
        Write-Host "`n✓ Current Environment: " -NoNewline -ForegroundColor Green
        Write-Host $env -ForegroundColor Yellow
        
        if ($env -eq "Production") {
            Write-Host "✓ Running in PRODUCTION mode" -ForegroundColor Green
            Write-Host "  → Using: appsettings.Production.json" -ForegroundColor White
        } elseif ($env -eq "Development") {
            Write-Host "⚠️  WARNING: Running in DEVELOPMENT mode" -ForegroundColor Red
            Write-Host "  → Using: appsettings.Development.json" -ForegroundColor White
        }
    } else {
        Write-Host "`n✓ ASPNETCORE_ENVIRONMENT not set (defaults to Production)" -ForegroundColor Yellow
        Write-Host "  → Using: appsettings.Production.json" -ForegroundColor White
    }

    # List all app settings
    Write-Host "`nAll Application Settings:" -ForegroundColor Cyan
    az webapp config appsettings list `
        --name $appServiceName `
        --resource-group $resourceGroup `
        --query "[].{Name:name, Value:value}" `
        --output table

} catch {
    Write-Host "✗ Error: $_" -ForegroundColor Red
}
