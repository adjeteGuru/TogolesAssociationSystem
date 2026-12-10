# Switch Both Workflows to Artifact-Free Deployment
# This script replaces both API and Blazor workflows with artifact-free versions

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Switch to Artifact-Free Deployments" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

$workflows = @(
    @{
        Name = "API"
        Old = ".github/workflows/deploy-api.yml"
        New = ".github/workflows/deploy-api-direct.yml"
        Backup = ".github/workflows/deploy-api.yml.backup"
    },
    @{
        Name = "Blazor"
        Old = ".github/workflows/deploy-blazor.yml"
        New = ".github/workflows/deploy-blazor-direct.yml"
        Backup = ".github/workflows/deploy-blazor.yml.backup"
    }
)

# Check if all new workflows exist
$allExist = $true
foreach ($wf in $workflows) {
    if (-not (Test-Path $wf.New)) {
        Write-Host "❌ Missing: $($wf.New)" -ForegroundColor Red
        $allExist = $false
    }
}

if (-not $allExist) {
    Write-Host ""
    Write-Host "Not all new workflows found. Please create them first." -ForegroundColor Yellow
    exit 1
}

Write-Host "✅ All new workflow files found" -ForegroundColor Green
Write-Host ""

# Warn about open files
Write-Host "⚠️  IMPORTANT: Close these files in Visual Studio:" -ForegroundColor Yellow
Write-Host "  - .github/workflows/deploy-api.yml" -ForegroundColor White
Write-Host "  - .github/workflows/deploy-blazor.yml" -ForegroundColor White
Write-Host ""
Write-Host "Press Enter when files are closed..." -ForegroundColor Yellow
Read-Host
Write-Host ""

# Process each workflow
foreach ($wf in $workflows) {
    Write-Host "Processing $($wf.Name) workflow..." -ForegroundColor Cyan
    
    # Backup
    if (Test-Path $wf.Old) {
        Write-Host "  Creating backup: $($wf.Backup)" -ForegroundColor Gray
        Copy-Item $wf.Old $wf.Backup -Force
        Write-Host "  ✅ Backup created" -ForegroundColor Green
    }
    
    # Replace
    Write-Host "  Replacing workflow..." -ForegroundColor Gray
    Remove-Item $wf.Old -Force -ErrorAction SilentlyContinue
    Rename-Item $wf.New $wf.Old
    
    Write-Host "  ✅ $($wf.Name) workflow replaced" -ForegroundColor Green
    Write-Host ""
}

Write-Host "=========================================" -ForegroundColor Green
Write-Host "Changes Applied" -ForegroundColor Green
Write-Host "=========================================" -ForegroundColor Green
Write-Host ""

Write-Host "What changed:" -ForegroundColor Cyan
Write-Host ""

Write-Host "API Workflow:" -ForegroundColor White
Write-Host "  ✅ Removed artifact upload/download" -ForegroundColor Green
Write-Host "  ✅ Combined build and deploy in single job" -ForegroundColor Green
Write-Host "  ✅ Deploys directly from build output" -ForegroundColor Green
Write-Host ""

Write-Host "Blazor Workflow:" -ForegroundColor White
Write-Host "  ✅ Removed artifact upload/download" -ForegroundColor Green
Write-Host "  ✅ Combined build and deploy in single job" -ForegroundColor Green
Write-Host "  ✅ Deploys directly from build output" -ForegroundColor Green
Write-Host ""

Write-Host "Result:" -ForegroundColor Cyan
Write-Host "  ✅ No storage quota issues" -ForegroundColor Green
Write-Host "  ✅ Faster deployments (no upload/download)" -ForegroundColor Green
Write-Host "  ✅ Simpler workflows (single job each)" -ForegroundColor Green
Write-Host ""

# Commit
Write-Host "Commit changes? (Y/N): " -ForegroundColor Yellow -NoNewline
$commit = Read-Host

if ($commit -eq 'Y' -or $commit -eq 'y') {
    Write-Host ""
    Write-Host "Staging files..." -ForegroundColor Yellow
    git add .github/workflows/
    
    Write-Host "Committing..." -ForegroundColor Yellow
    git commit -m "fix: switch both API and Blazor to artifact-free deployment"
    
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
Write-Host "  2. Both workflows will now deploy without artifacts" -ForegroundColor White
Write-Host "  3. No more storage quota issues! ✅" -ForegroundColor White
Write-Host ""

Write-Host "Backups saved:" -ForegroundColor Gray
foreach ($wf in $workflows) {
    Write-Host "  - $($wf.Backup)" -ForegroundColor Gray
}
Write-Host ""
