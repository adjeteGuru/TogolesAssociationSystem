# Deploy CORS Fix to Azure
# This script commits and pushes your changes to trigger GitHub Actions deployment

Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "Deploy CORS Fix to Azure" -ForegroundColor Cyan
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host ""

# Check current branch
$currentBranch = git branch --show-current
Write-Host "Current branch: $currentBranch" -ForegroundColor Yellow

if ($currentBranch -ne "master" -and $currentBranch -ne "main") {
    Write-Host "⚠️  Warning: You're not on master or main branch!" -ForegroundColor Yellow
    Write-Host "Current branch: $currentBranch" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Do you want to continue? (Y/N): " -ForegroundColor Yellow -NoNewline
    $continue = Read-Host
    
    if ($continue -ne 'Y' -and $continue -ne 'y') {
        Write-Host "Deployment cancelled." -ForegroundColor Red
        exit 0
    }
}

# Show status
Write-Host ""
Write-Host "Checking git status..." -ForegroundColor Yellow
git status --short

Write-Host ""
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "Changes to be committed:" -ForegroundColor Cyan
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "1. Workflow fixes (.github/workflows/)" -ForegroundColor White
Write-Host "   - Added master branch trigger" -ForegroundColor Gray
Write-Host "   - Fixed project paths" -ForegroundColor Gray
Write-Host ""
Write-Host "2. CORS configuration (TogolesAssociationSystem.API/Program.cs)" -ForegroundColor White
Write-Host "   - Added Static Web App origin" -ForegroundColor Gray
Write-Host "   - Enabled credentials support" -ForegroundColor Gray
Write-Host ""

Write-Host "Ready to commit and push? (Y/N): " -ForegroundColor Yellow -NoNewline
$confirm = Read-Host

if ($confirm -ne 'Y' -and $confirm -ne 'y') {
    Write-Host "Deployment cancelled." -ForegroundColor Red
    exit 0
}

# Commit workflow fixes
Write-Host ""
Write-Host "Committing workflow fixes..." -ForegroundColor Yellow
git add .github/workflows/
git add .github/WORKFLOWS_FIXED.md
git commit -m "Fix GitHub Actions workflows: correct paths and branch triggers"

if ($LASTEXITCODE -ne 0) {
    Write-Host "⚠️  No workflow changes to commit (already committed or no changes)" -ForegroundColor Yellow
}

# Commit CORS fix (if not already committed)
Write-Host ""
Write-Host "Committing CORS configuration..." -ForegroundColor Yellow
git add TogolesAssociationSystem.API/Program.cs
git commit -m "Fix CORS: Add Static Web App origin with credentials support"

if ($LASTEXITCODE -ne 0) {
    Write-Host "⚠️  No Program.cs changes to commit (already committed or no changes)" -ForegroundColor Yellow
}

# Push to remote
Write-Host ""
Write-Host "Pushing to remote..." -ForegroundColor Yellow
git push origin $currentBranch

if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Push failed!" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "=====================================" -ForegroundColor Green
Write-Host "✅ Successfully pushed to GitHub!" -ForegroundColor Green
Write-Host "=====================================" -ForegroundColor Green
Write-Host ""
Write-Host "GitHub Actions will now deploy your API with the CORS fix." -ForegroundColor White
Write-Host ""
Write-Host "📊 Monitor deployment:" -ForegroundColor Cyan
Write-Host "   https://github.com/adjeteGuru/TogolesAssociationSystem/actions" -ForegroundColor White
Write-Host ""
Write-Host "⏱️  Deployment usually takes 5-10 minutes" -ForegroundColor Yellow
Write-Host ""
Write-Host "🧪 After deployment, test your app at:" -ForegroundColor Cyan
Write-Host "   https://thankful-moss-00aa88100.2.azurestaticapps.net" -ForegroundColor White
Write-Host ""
Write-Host "✅ Expected result:" -ForegroundColor Green
Write-Host "   - No CORS errors in browser console" -ForegroundColor Gray
Write-Host "   - Login and refresh token work" -ForegroundColor Gray
Write-Host "   - API calls succeed with cookies" -ForegroundColor Gray
Write-Host ""

# Open browser to GitHub Actions
Write-Host "Open GitHub Actions in browser? (Y/N): " -ForegroundColor Yellow -NoNewline
$openBrowser = Read-Host

if ($openBrowser -eq 'Y' -or $openBrowser -eq 'y') {
    Start-Process "https://github.com/adjeteGuru/TogolesAssociationSystem/actions"
}

Write-Host ""
Write-Host "Deployment initiated! 🚀" -ForegroundColor Green
Write-Host ""
