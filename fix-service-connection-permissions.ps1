# Fix Azure Service Connection Permissions
# This grants the service principal the necessary permissions to configure App Service

$subscriptionId = "99ab8409-0b43-46e2-8cd6-2d5b04512ba4"
$resourceGroupName = "TogoSolidarity-RG"  # Update if different
$appServiceName = "togosolidariteapi"
$servicePrincipalObjectId = "c4830ac0-18d3-4f4a-9afb-691b4f4524b3"  # From your error message

Write-Host "🔧 Fixing Azure Service Connection Permissions..." -ForegroundColor Cyan
Write-Host "Subscription: $subscriptionId" -ForegroundColor White
Write-Host "Resource Group: $resourceGroupName" -ForegroundColor White
Write-Host "App Service: $appServiceName" -ForegroundColor White
Write-Host "Service Principal: $servicePrincipalObjectId" -ForegroundColor White
Write-Host ""

# Method 1: Grant Contributor role at Resource Group level (Recommended)
Write-Host "Option 1: Grant 'Contributor' role to Service Principal on Resource Group" -ForegroundColor Yellow
Write-Host "This will allow the pipeline to deploy and configure the App Service" -ForegroundColor White
Write-Host ""
Write-Host "Run this command:" -ForegroundColor Green
Write-Host "az role assignment create --assignee-object-id $servicePrincipalObjectId --role 'Contributor' --scope /subscriptions/$subscriptionId/resourceGroups/$resourceGroupName" -ForegroundColor Cyan

Write-Host "`n----------------------------------------`n" -ForegroundColor Gray

# Method 2: More restrictive - only Web App Contributor
Write-Host "Option 2: Grant 'Web App Contributor' role (More restrictive)" -ForegroundColor Yellow
Write-Host "This only allows web app management, not other resources" -ForegroundColor White
Write-Host ""
Write-Host "Run this command:" -ForegroundColor Green
Write-Host "az role assignment create --assignee-object-id $servicePrincipalObjectId --role 'Website Contributor' --scope /subscriptions/$subscriptionId/resourceGroups/$resourceGroupName/providers/Microsoft.Web/sites/$appServiceName" -ForegroundColor Cyan

Write-Host "`n----------------------------------------`n" -ForegroundColor Gray

# Verify current permissions
Write-Host "To verify current permissions, run:" -ForegroundColor Yellow
Write-Host "az role assignment list --assignee $servicePrincipalObjectId --scope /subscriptions/$subscriptionId/resourceGroups/$resourceGroupName --output table" -ForegroundColor Cyan

Write-Host "`n========================================" -ForegroundColor Green
Write-Host "RECOMMENDED ACTION:" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green
Write-Host "Run Option 1 (Contributor role) to allow full pipeline functionality" -ForegroundColor White
Write-Host ""
Write-Host "After granting permissions, wait 5-10 minutes for Azure to propagate the changes, then re-run your pipeline." -ForegroundColor Yellow
