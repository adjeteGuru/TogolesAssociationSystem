# Find your Azure Resource Group name
# This will show all resource groups in your Azure subscription

Write-Host "Finding Azure Resource Groups..." -ForegroundColor Cyan

try {
    # List all resource groups
    $resourceGroups = az group list --query "[].{Name:name, Location:location}" -o table

    Write-Host "`nYour Azure Resource Groups:" -ForegroundColor Green
    Write-Host $resourceGroups

    Write-Host "`n" -ForegroundColor Yellow
    Write-Host "Find the resource group that contains your App Service 'togosolidariteapi'" -ForegroundColor Yellow
    Write-Host "Common names: TogoSolidarity-RG, TogoSolidarity, or similar" -ForegroundColor White
    
    # Try to find the specific resource group for the app service
    Write-Host "`nSearching for App Service 'togosolidariteapi'..." -ForegroundColor Cyan
    $appServiceRG = az webapp list --query "[?name=='togosolidariteapi'].resourceGroup" -o tsv
    
    if ($appServiceRG) {
        Write-Host "`n✓ Found it! Your Resource Group is: " -NoNewline -ForegroundColor Green
        Write-Host $appServiceRG -ForegroundColor Yellow
        Write-Host "`nUpdate your pipeline with this value if it's different from 'TogoSolidarity-RG'" -ForegroundColor White
    }
} catch {
    Write-Host "✗ Error: $_" -ForegroundColor Red
    Write-Host "`nAlternatively, check in Azure Portal:" -ForegroundColor Yellow
    Write-Host "1. Go to https://portal.azure.com" -ForegroundColor White
    Write-Host "2. Search for your App Service: togosolidariteapi" -ForegroundColor White
    Write-Host "3. Look at the 'Resource group' field" -ForegroundColor White
}
