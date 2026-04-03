# Commit Simplified Workflows
# This script commits the workflow cleanup and pushes to GitHub

Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "Commit Simplified Workflows" -ForegroundColor Cyan
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host ""

# Check current branch
$currentBranch = git branch --show-current
Write-Host "Current branch: $currentBranch" -ForegroundColor Yellow
Write-Host ""

# Show what's changed
Write-Host "Workflow changes:" -ForegroundColor Cyan
Write-Host "  ✅ Created: build-test.yml (simple build & test)" -ForegroundColor Green
Write-Host "  ✅ Kept: deploy-api.yml (API deployment)" -ForegroundColor Green
Write-Host "  ✅ Kept: deploy-blazor.yml (Blazor deployment)" -ForegroundColor Green
Write-Host "  ✅ Kept: cleanup-artifacts.yml (storage management)" -ForegroundColor Green
Write-Host "  ❌ Removed: dev-build.yml (complex, external dependencies)" -ForegroundColor Red
Write-Host "  ❌ Removed: build-and-deploy.yml (redundant)" -ForegroundColor Red
Write-Host ""

Write-Host "Ready to commit and push? (Y/N): " -ForegroundColor Yellow -NoNewline
$confirm = Read-Host

if ($confirm -ne 'Y' -and $confirm -ne 'y') {
    Write-Host "Operation cancelled." -ForegroundColor Red
    exit 0
}

# Stage all workflow changes
Write-Host ""
Write-Host "Staging workflow changes..." -ForegroundColor Yellow
git add .github/workflows/
git add .github/WORKFLOWS_SIMPLIFIED.md

# Commit
Write-Host "Committing changes..." -ForegroundColor Yellow
git commit -m "Simplify workflows: remove redundant files, keep essential ones

- Created build-test.yml for simple CI
- Kept deploy-api.yml for API deployment
- Kept deploy-blazor.yml for Blazor deployment
- Kept cleanup-artifacts.yml for storage management
- Removed dev-build.yml (complex external dependencies)
- Removed build-and-deploy.yml (redundant with separate deployments)"

if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Commit failed!" -ForegroundColor Red
    exit 1
}

# Push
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
Write-Host "🎯 Next Steps:" -ForegroundColor Cyan
Write-Host ""
Write-Host "1. Check build status:" -ForegroundColor White
Write-Host "   https://github.com/adjeteGuru/TogolesAssociationSystem/actions" -ForegroundColor Gray
Write-Host ""
Write-Host "2. You should see 'Build and Test Solution' workflow running" -ForegroundColor White
Write-Host ""
Write-Host "3. Once build passes, merge to master to deploy:" -ForegroundColor White
Write-Host "   git checkout master" -ForegroundColor Gray
Write-Host "   git merge $currentBranch" -ForegroundColor Gray
Write-Host "   git push origin master" -ForegroundColor Gray
Write-Host ""

# Open browser
Write-Host "Open GitHub Actions in browser? (Y/N): " -ForegroundColor Yellow -NoNewline
$openBrowser = Read-Host

if ($openBrowser -eq 'Y' -or $openBrowser -eq 'y') {
    Start-Process "https://github.com/adjeteGuru/TogolesAssociationSystem/actions"
}

Write-Host ""
Write-Host "✅ Workflows simplified! Your builds should be more reliable now. 🚀" -ForegroundColor Green
Write-Host ""
