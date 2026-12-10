# Pipeline Cleanup Script
# This script identifies and removes unused pipeline files (Azure DevOps and GitHub workflows)

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Pipeline Cleanup Utility" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

# Define current working pipelines
$activePipelines = @(
    "azure-pipelines.yml"
)

# Search for all YAML files in the repository
Write-Host "[Step 1/4] Scanning for pipeline files..." -ForegroundColor Yellow
$allYmlFiles = Get-ChildItem -Path . -Include "*.yml","*.yaml" -Recurse -File | 
    Where-Object { 
        $_.FullName -notlike "*\node_modules\*" -and 
        $_.FullName -notlike "*\obj\*" -and 
        $_.FullName -notlike "*\bin\*" 
    }

Write-Host "        Found $($allYmlFiles.Count) YAML files" -ForegroundColor White
Write-Host ""

# Categorize files
$azureDevOpsPipelines = @()
$githubWorkflows = @()
$otherYamlFiles = @()

foreach ($file in $allYmlFiles) {
    $relativePath = $file.FullName.Replace((Get-Location).Path + "\", "")
    
    if ($relativePath -like ".github\workflows\*") {
        $githubWorkflows += $file
    }
    elseif ($relativePath -like "azure-pipelines*.yml" -or $relativePath -like "*pipeline*.yml") {
        $azureDevOpsPipelines += $file
    }
    else {
        $otherYamlFiles += $file
    }
}

Write-Host "[Step 2/4] Categorizing pipeline files..." -ForegroundColor Yellow
Write-Host ""

# Display Azure DevOps Pipelines
Write-Host "Azure DevOps Pipelines:" -ForegroundColor Cyan
Write-Host "----------------------------------------" -ForegroundColor Cyan
if ($azureDevOpsPipelines.Count -eq 0) {
    Write-Host "  None found" -ForegroundColor Gray
} else {
    foreach ($file in $azureDevOpsPipelines) {
        $relativePath = $file.FullName.Replace((Get-Location).Path + "\", "")
        $isActive = $activePipelines -contains $file.Name
        $status = if ($isActive) { "[ACTIVE]" } else { "[UNUSED]" }
        $color = if ($isActive) { "Green" } else { "Yellow" }
        Write-Host "  $status $relativePath" -ForegroundColor $color
    }
}
Write-Host ""

# Display GitHub Workflows
Write-Host "GitHub Workflows:" -ForegroundColor Cyan
Write-Host "----------------------------------------" -ForegroundColor Cyan
if ($githubWorkflows.Count -eq 0) {
    Write-Host "  None found" -ForegroundColor Gray
} else {
    foreach ($file in $githubWorkflows) {
        $relativePath = $file.FullName.Replace((Get-Location).Path + "\", "")
        Write-Host "  [CAN DELETE] $relativePath" -ForegroundColor Yellow
        Write-Host "    Reason: Using Azure DevOps, not GitHub Actions" -ForegroundColor Gray
    }
}
Write-Host ""

# Display Other YAML Files
Write-Host "Other YAML Files:" -ForegroundColor Cyan
Write-Host "----------------------------------------" -ForegroundColor Cyan
if ($otherYamlFiles.Count -eq 0) {
    Write-Host "  None found" -ForegroundColor Gray
} else {
    foreach ($file in $otherYamlFiles) {
        $relativePath = $file.FullName.Replace((Get-Location).Path + "\", "")
        Write-Host "  [KEEP] $relativePath" -ForegroundColor White
        Write-Host "    (Not a pipeline file)" -ForegroundColor Gray
    }
}
Write-Host ""

# Identify files to delete
$filesToDelete = @()

# Add unused Azure DevOps pipelines
foreach ($file in $azureDevOpsPipelines) {
    if ($activePipelines -notcontains $file.Name) {
        $filesToDelete += $file
    }
}

# Add all GitHub workflows (since using Azure DevOps)
$filesToDelete += $githubWorkflows

Write-Host "[Step 3/4] Files recommended for deletion:" -ForegroundColor Yellow
Write-Host "=========================================" -ForegroundColor Cyan
if ($filesToDelete.Count -eq 0) {
    Write-Host "  No files to delete! Your repository is clean." -ForegroundColor Green
    Write-Host ""
    exit 0
}

foreach ($file in $filesToDelete) {
    $relativePath = $file.FullName.Replace((Get-Location).Path + "\", "")
    Write-Host "  - $relativePath" -ForegroundColor Yellow
}
Write-Host ""

# Ask for confirmation
Write-Host "[Step 4/4] Cleanup Confirmation" -ForegroundColor Yellow
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "This will delete $($filesToDelete.Count) file(s)." -ForegroundColor White
Write-Host ""
Write-Host "Files to delete:" -ForegroundColor Yellow
foreach ($file in $filesToDelete) {
    Write-Host "  - $($file.FullName.Replace((Get-Location).Path + "\", ""))" -ForegroundColor Red
}
Write-Host ""

$confirm = Read-Host "Do you want to DELETE these files? (yes/no)"

if ($confirm -ne "yes") {
    Write-Host ""
    Write-Host "Cleanup cancelled. No files were deleted." -ForegroundColor Yellow
    Write-Host ""
    
    # Offer to create a backup script instead
    $backup = Read-Host "Create a backup/archive script instead? (y/n)"
    if ($backup -eq "y") {
        $backupScript = @"
# Backup Unused Pipeline Files
# Run this to archive (not delete) unused pipelines

`$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
`$backupDir = "pipeline-backup-`$timestamp"
New-Item -ItemType Directory -Path `$backupDir -Force | Out-Null

"@
        foreach ($file in $filesToDelete) {
            $relativePath = $file.FullName.Replace((Get-Location).Path + "\", "")
            $backupScript += "`nCopy-Item `"$relativePath`" `"`$backupDir\$(Split-Path $relativePath -Leaf)`""
        }
        
        $backupScript += @"

Write-Host "Files backed up to: `$backupDir" -ForegroundColor Green
Write-Host "You can now safely delete the originals or keep them archived."
"@
        
        Set-Content -Path "backup-unused-pipelines.ps1" -Value $backupScript
        Write-Host ""
        Write-Host "Backup script created: backup-unused-pipelines.ps1" -ForegroundColor Green
        Write-Host "Run it to archive unused pipelines before deletion." -ForegroundColor White
    }
    
    exit 0
}

# Delete files
Write-Host ""
Write-Host "Deleting files..." -ForegroundColor Yellow

$deletedCount = 0
$failedCount = 0

foreach ($file in $filesToDelete) {
    try {
        $relativePath = $file.FullName.Replace((Get-Location).Path + "\", "")
        Remove-Item -Path $file.FullName -Force
        Write-Host "  [DELETED] $relativePath" -ForegroundColor Red
        $deletedCount++
    }
    catch {
        Write-Host "  [FAILED] $relativePath - $($_.Exception.Message)" -ForegroundColor Red
        $failedCount++
    }
}

Write-Host ""
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Cleanup Summary:" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "  Deleted:  $deletedCount file(s)" -ForegroundColor Green
Write-Host "  Failed:   $failedCount file(s)" -ForegroundColor Red
Write-Host "  Active:   $($activePipelines.Count) pipeline(s)" -ForegroundColor White
Write-Host ""

if ($deletedCount -gt 0) {
    Write-Host "Next Steps:" -ForegroundColor Yellow
    Write-Host "1. Review the changes with: git status" -ForegroundColor White
    Write-Host "2. Commit the deletions:" -ForegroundColor White
    Write-Host "   git add -A" -ForegroundColor Gray
    Write-Host "   git commit -m `"Cleanup: Remove unused pipeline files`"" -ForegroundColor Gray
    Write-Host "   git push origin master" -ForegroundColor Gray
    Write-Host ""
    
    Write-Host "Also consider cleaning up:" -ForegroundColor Yellow
    Write-Host "  - Old workflow documentation in .github/*.md" -ForegroundColor White
    Write-Host "  - Unused setup scripts (switch-both-workflows.ps1, etc.)" -ForegroundColor White
}

Write-Host ""
Write-Host "Cleanup complete!" -ForegroundColor Green
