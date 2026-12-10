# PowerShell script to get Azure Static Web App deployment token
# Run this to retrieve the deployment token for your Static Web App

$resourceGroup = "TogoSolidarity-RG"  # Update with your resource group name
$staticWebAppName = "togolesesolidarityweb"

Write-Host "Retrieving deployment token for Static Web App: $staticWebAppName" -ForegroundColor Cyan

try {
    # Get the deployment token
    $token = az staticwebapp secrets list `
        --name $staticWebAppName `
        --resource-group $resourceGroup `
        --query "properties.apiKey" `
        --output tsv

    if ($token) {
        Write-Host "`n✓ Deployment Token Retrieved Successfully!" -ForegroundColor Green
        Write-Host "`nToken (copy this to Azure DevOps as a SECRET variable):" -ForegroundColor Yellow
        Write-Host $token -ForegroundColor White
        Write-Host "`n⚠️  IMPORTANT: Keep this token secret! Do not commit it to source control." -ForegroundColor Red
    } else {
        Write-Host "✗ Failed to retrieve token. Please check your resource group and app name." -ForegroundColor Red
    }
} catch {
    Write-Host "✗ Error: $_" -ForegroundColor Red
    Write-Host "`nAlternative: Get token from Azure Portal:" -ForegroundColor Yellow
    Write-Host "1. Go to https://portal.azure.com" -ForegroundColor White
    Write-Host "2. Navigate to your Static Web App: $staticWebAppName" -ForegroundColor White
    Write-Host "3. Go to Overview → Manage deployment token" -ForegroundColor White
    Write-Host "4. Copy the deployment token" -ForegroundColor White
}
