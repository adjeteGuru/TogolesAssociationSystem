# Switch Azure Auto-Generated Workflow to Direct Deployment
# This replaces the artifact-based workflow with a direct deployment version

Write-Host "============================================" -ForegroundColor Cyan
Write-Host "Switch Azure Workflow to Direct Deployment" -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""

$oldWorkflow = ".github/workflows/master_togolesesolidarityapi(live).yml"
$newWorkflow = ".github/workflows/master_togolesesolidarityapi-direct.yml"
$backupWorkflow = ".github/workflows/master_togolesesolidarityapi(live).yml.backup"

# Check if new workflow exists
if (-not (Test-Path $newWorkflow)) {
    Write-Host "❌ New workflow not found: $newWorkflow" -ForegroundColor Red
    exit 1
}

Write-Host "✅ New workflow found" -ForegroundColor Green
Write-Host ""

# Backup old workflow
if (Test-Path $oldWorkflow) {
    Write-Host "Creating backup..." -ForegroundColor Yellow
    Copy-Item $oldWorkflow $backupWorkflow -Force
    Write-Host "✅ Backup created: $backupWorkflow" -ForegroundColor Green
    Write-Host ""
}

# Replace
Write-Host "Replacing workflow..." -ForegroundColor Yellow
Remove-Item $oldWorkflow -Force
Rename-Item $newWorkflow ".github/workflows/master_togolesesolidarityapi(live).yml"

Write-Host "✅ Workflow replaced!" -ForegroundColor Green
Write-Host ""

Write-Host "============================================" -ForegroundColor Green
Write-Host "What Changed?" -ForegroundColor Green
Write-Host "============================================" -ForegroundColor Green
Write-Host ""

Write-Host "Before (With Artifacts):" -ForegroundColor Yellow
Write-Host "  Job 1: Build → Upload artifact (1116 files) ❌ QUOTA EXCEEDED" -ForegroundColor Red
Write-Host "  Job 2: Download artifact → Deploy" -ForegroundColor Gray
Write-Host ""

Write-Host "After (Direct Deployment):" -ForegroundColor Green
Write-Host "  Single Job: Build → Deploy directly ✅" -ForegroundColor Green
Write-Host "  - No artifacts" -ForegroundColor White
Write-Host "  - No storage quota issues" -ForegroundColor White
Write-Host "  - Faster deployment" -ForegroundColor White
Write-Host ""

Write-Host "Benefits:" -ForegroundColor Cyan
Write-Host "  ✅ Bypasses storage quota completely" -ForegroundColor Green
Write-Host "  ✅ Faster (no upload/download)" -ForegroundColor Green
Write-Host "  ✅ Simpler (single job)" -ForegroundColor Green
Write-Host ""

Write-Host "Commit changes? (Y/N): " -ForegroundColor Yellow -NoNewline
$commit = Read-Host

if ($commit -eq 'Y' -or $commit -eq 'y') {
    Write-Host ""
    Write-Host "Staging files..." -ForegroundColor Yellow
    git add ".github/workflows/"
    
    Write-Host "Committing..." -ForegroundColor Yellow
    git commit -m "fix: switch Azure workflow to direct deployment (no artifacts)"
    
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
            Write-Host ""
            Write-Host "Deployment will start automatically!" -ForegroundColor Cyan
        }
    }
}

Write-Host ""
Write-Host "✅ Done! Next deployment will work without quota issues." -ForegroundColor Green
Write-Host ""
