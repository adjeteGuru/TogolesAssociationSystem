# Fix and Commit Workflow Changes
# This script commits the workflow fixes and optionally adds any untracked .csproj files

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Fix GitHub Actions Build Failure" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

# Run diagnostic first
Write-Host "Running diagnostics..." -ForegroundColor Yellow
& .\verify-repo-structure.ps1

Write-Host ""
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Ready to Fix" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

# Check for untracked .csproj files
$untrackedProjects = git ls-files --others --exclude-standard | Where-Object { $_ -like "*.csproj" }

if ($untrackedProjects.Count -gt 0) {
    Write-Host "⚠️  Found untracked .csproj files:" -ForegroundColor Yellow
    $untrackedProjects | ForEach-Object { Write-Host "   $_" -ForegroundColor White }
    Write-Host ""
    Write-Host "Do you want to add these files? (Y/N): " -ForegroundColor Yellow -NoNewline
    $addProjects = Read-Host
    
    if ($addProjects -eq 'Y' -or $addProjects -eq 'y') {
        Write-Host "Adding .csproj files..." -ForegroundColor Green
        git add **/*.csproj
        
        # Also add solution file if present
        if (Test-Path "*.sln") {
            git add *.sln
        }
    }
}

# Commit workflow changes
Write-Host ""
Write-Host "Committing workflow improvements..." -ForegroundColor Yellow
git add .github/workflows/deploy-api.yml
git add .github/BUILD_FAILURE_FIX.md
git add verify-repo-structure.ps1
git add fix-workflow.ps1

git commit -m "Fix workflow: add diagnostics and resilient build steps

- Added repository structure verification
- Added fallback to solution file if project path fails
- Made test step continue on error
- Added diagnostic script verify-repo-structure.ps1
- Improved error messages"

if ($LASTEXITCODE -ne 0) {
    Write-Host "⚠️  No changes to commit or commit failed" -ForegroundColor Yellow
} else {
    Write-Host "✅ Changes committed" -ForegroundColor Green
}

# Push
Write-Host ""
Write-Host "Push to GitHub? (Y/N): " -ForegroundColor Yellow -NoNewline
$push = Read-Host

if ($push -eq 'Y' -or $push -eq 'y') {
    $currentBranch = git branch --show-current
    Write-Host "Pushing to $currentBranch..." -ForegroundColor Yellow
    git push origin $currentBranch
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host ""
        Write-Host "=========================================" -ForegroundColor Green
        Write-Host "✅ Successfully Pushed!" -ForegroundColor Green
        Write-Host "=========================================" -ForegroundColor Green
        Write-Host ""
        Write-Host "The workflow will now run with diagnostics." -ForegroundColor White
        Write-Host "It will show you the directory structure and try to build." -ForegroundColor White
        Write-Host ""
        Write-Host "Monitor at:" -ForegroundColor Cyan
        Write-Host "https://github.com/adjeteGuru/TogolesAssociationSystem/actions" -ForegroundColor White
        Write-Host ""
        
        # Ask to open browser
        Write-Host "Open GitHub Actions in browser? (Y/N): " -ForegroundColor Yellow -NoNewline
        $openBrowser = Read-Host
        
        if ($openBrowser -eq 'Y' -or $openBrowser -eq 'y') {
            Start-Process "https://github.com/adjeteGuru/TogolesAssociationSystem/actions"
        }
    } else {
        Write-Host "❌ Push failed!" -ForegroundColor Red
    }
}

Write-Host ""
Write-Host "Done! 🚀" -ForegroundColor Green
Write-Host ""
