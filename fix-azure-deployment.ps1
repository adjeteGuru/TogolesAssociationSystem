# Fix Azure Deployment - Use Publish Profile
# This script updates the deploy-api.yml to use publish profile instead of service principal

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Fix Azure Deployment Authentication" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

$workflowFile = ".github\workflows\deploy-api.yml"

Write-Host "Issue: Azure login failing because AZURE_CREDENTIALS secret is not configured properly" -ForegroundColor Yellow
Write-Host ""
Write-Host "Solution: Use publish profile instead (simpler and more reliable)" -ForegroundColor Green
Write-Host ""

# Check if file is open in Visual Studio
$processes = Get-Process -Name "devenv" -ErrorAction SilentlyContinue
if ($processes) {
    Write-Host "⚠️  Visual Studio is running. Please close Visual Studio or close the deploy-api.yml file." -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Then run this script again." -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Or manually edit the file:" -ForegroundColor Cyan
    Write-Host "1. Open .github\workflows\deploy-api.yml" -ForegroundColor White
    Write-Host "2. Find the 'deploy-api' job" -ForegroundColor White
    Write-Host "3. Remove these steps:" -ForegroundColor White
    Write-Host "   - Login to Azure" -ForegroundColor Gray
    Write-Host "   - Azure logout" -ForegroundColor Gray
    Write-Host "4. In 'Deploy to Azure App Service', replace:" -ForegroundColor White
    Write-Host "   slot-name: ..." -ForegroundColor Gray
    Write-Host "   with:" -ForegroundColor White
    Write-Host "   publish-profile:" ' ${{ secrets.AZURE_API_PUBLISH_PROFILE }}' -ForegroundColor Gray
    Write-Host ""
    exit 1
}

Write-Host "Reading workflow file..." -ForegroundColor Yellow
$content = Get-Content $workflowFile -Raw

# Create the replacement
$oldDeploySection = @"
    - name: Download API artifact
      uses: actions/download-artifact@v4
      with:
        name: api-release-`${{ github.sha }}
        path: ./api-release
    
    - name: Login to Azure
      uses: azure/login@v1
      with:
        creds: `${{ secrets.AZURE_CREDENTIALS }}
    
    - name: Deploy to Azure App Service
      uses: azure/webapps-deploy@v3
      with:
        app-name: `${{ env.AZURE_API_APP_NAME }}
        package: ./api-release
        slot-name: `${{ github.event.inputs.environment == 'Staging' && 'staging' || 'production' }}
    
    - name: Azure logout
      run: az logout
      if: always()
"@

$newDeploySection = @"
    - name: Download API artifact
      uses: actions/download-artifact@v4
      with:
        name: api-release-`${{ github.sha }}
        path: ./api-release
    
    - name: Deploy to Azure App Service
      uses: azure/webapps-deploy@v3
      with:
        app-name: `${{ env.AZURE_API_APP_NAME }}
        publish-profile: `${{ secrets.AZURE_API_PUBLISH_PROFILE }}
        package: ./api-release
"@

if ($content -match [regex]::Escape($oldDeploySection)) {
    Write-Host "✅ Found deployment section to fix" -ForegroundColor Green
    $newContent = $content.Replace($oldDeploySection, $newDeploySection)
    
    # Backup original
    Copy-Item $workflowFile "$workflowFile.backup"
    Write-Host "✅ Created backup: $workflowFile.backup" -ForegroundColor Green
    
    # Write new content
    Set-Content -Path $workflowFile -Value $newContent -NoNewline
    Write-Host "✅ Updated workflow file" -ForegroundColor Green
    Write-Host ""
    
    Write-Host "=========================================" -ForegroundColor Green
    Write-Host "Changes Applied Successfully!" -ForegroundColor Green
    Write-Host "=========================================" -ForegroundColor Green
    Write-Host ""
    Write-Host "What changed:" -ForegroundColor Cyan
    Write-Host "  ❌ Removed: Login to Azure (service principal)" -ForegroundColor Red
    Write-Host "  ❌ Removed: Azure logout" -ForegroundColor Red
    Write-Host "  ❌ Removed: slot-name parameter" -ForegroundColor Red
    Write-Host "  ✅ Added: publish-profile parameter" -ForegroundColor Green
    Write-Host ""
    Write-Host "Next steps:" -ForegroundColor Cyan
    Write-Host "1. Get your publish profile from Azure Portal" -ForegroundColor White
    Write-Host "   See: .github\GET_PUBLISH_PROFILE.md" -ForegroundColor Gray
    Write-Host ""
    Write-Host "2. Add it to GitHub Secrets as: AZURE_API_PUBLISH_PROFILE" -ForegroundColor White
    Write-Host "   Go to: https://github.com/adjeteGuru/TogolesAssociationSystem/settings/secrets/actions" -ForegroundColor Gray
    Write-Host ""
    Write-Host "3. Commit and push the workflow fix:" -ForegroundColor White
    Write-Host "   git add .github/workflows/deploy-api.yml" -ForegroundColor Gray
    Write-Host "   git commit -m 'Fix: use publish profile for Azure deployment'" -ForegroundColor Gray
    Write-Host "   git push" -ForegroundColor Gray
    Write-Host ""
} else {
    Write-Host "⚠️  Could not find the expected deployment section" -ForegroundColor Yellow
    Write-Host "The file might have already been modified or has a different structure" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Please manually edit the file following the instructions in:" -ForegroundColor Cyan
    Write-Host ".github\GET_PUBLISH_PROFILE.md" -ForegroundColor White
}
