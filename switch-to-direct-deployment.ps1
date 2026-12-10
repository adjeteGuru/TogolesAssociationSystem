# Switch to Artifact-Free Deployment Workflow
# This script replaces the old workflow with the new one that doesn't use artifacts

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Switch to Artifact-Free Deployment" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

$oldWorkflow = ".github/workflows/deploy-api.yml"
$newWorkflow = ".github/workflows/deploy-api-direct.yml"
$backupWorkflow = ".github/workflows/deploy-api.yml.backup"

# Check if files exist
if (-not (Test-Path $newWorkflow)) {
    Write-Host "❌ New workflow file not found: $newWorkflow" -ForegroundColor Red
    Write-Host "Make sure you created it first!" -ForegroundColor Yellow
    exit 1
}

Write-Host "✅ New workflow file found" -ForegroundColor Green
Write-Host ""

# Check if old workflow is open in VS
Write-Host "⚠️  IMPORTANT: Close $oldWorkflow in Visual Studio before continuing!" -ForegroundColor Yellow
Write-Host ""
Write-Host "Press Enter when file is closed..." -ForegroundColor Yellow
Read-Host

# Backup old workflow
if (Test-Path $oldWorkflow) {
    Write-Host "Creating backup: $backupWorkflow" -ForegroundColor Yellow
    Copy-Item $oldWorkflow $backupWorkflow -Force
    Write-Host "✅ Backup created" -ForegroundColor Green
    Write-Host ""
}

# Replace old with new
Write-Host "Replacing workflow..." -ForegroundColor Yellow
Remove-Item $oldWorkflow -Force
Rename-Item $newWorkflow $oldWorkflow

Write-Host "✅ Workflow replaced" -ForegroundColor Green
Write-Host ""

# Show what changed
Write-Host "Changes:" -ForegroundColor Cyan
Write-Host "  ✅ Removed artifact upload/download steps" -ForegroundColor White
Write-Host "  ✅ Combined build and deploy into single job" -ForegroundColor White
Write-Host "  ✅ Deploys directly from build output" -ForegroundColor White
Write-Host "  ✅ No storage quota issues!" -ForegroundColor White
Write-Host ""

# Commit
Write-Host "Commit changes? (Y/N): " -ForegroundColor Yellow -NoNewline
$commit = Read-Host

if ($commit -eq 'Y' -or $commit -eq 'y') {
    Write-Host ""
    Write-Host "Staging files..." -ForegroundColor Yellow
    git add .github/workflows/
    
    Write-Host "Committing..." -ForegroundColor Yellow
    git commit -m "fix: deploy without artifacts to bypass storage quota"
    
    Write-Host "✅ Committed" -ForegroundColor Green
    Write-Host ""
    
    Write-Host "Push to GitHub? (Y/N): " -ForegroundColor Yellow -NoNewline
    $push = Read-Host
    
    if ($push -eq 'Y' -or $push -eq 'y') {
        Write-Host ""
        Write-Host "Pushing..." -ForegroundColor Yellow
        git push origin master
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host "✅ Pushed successfully!" -ForegroundColor Green
        } else {
            Write-Host "❌ Push failed" -ForegroundColor Red
        }
    }
}

Write-Host ""
Write-Host "=========================================" -ForegroundColor Green
Write-Host "Done!" -ForegroundColor Green
Write-Host "=========================================" -ForegroundColor Green
Write-Host ""

Write-Host "Next steps:" -ForegroundColor Cyan
Write-Host "  1. Go to: https://github.com/adjeteGuru/TogolesAssociationSystem/actions" -ForegroundColor White
Write-Host "  2. Trigger deployment manually or push a code change" -ForegroundColor White
Write-Host "  3. Watch it deploy without artifact storage issues! ✅" -ForegroundColor White
Write-Host ""

Write-Host "Backup saved at: $backupWorkflow" -ForegroundColor Gray
Write-Host ""
