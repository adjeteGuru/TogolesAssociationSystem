# Delete Old GitHub Artifacts
# This script deletes artifacts older than 1 day to free up storage

$repo = "adjeteGuru/TogolesAssociationSystem"
$daysToKeep = 1

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "GitHub Artifacts Cleanup" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

# Check if GitHub CLI is installed
try {
    gh --version > $null 2>&1
} catch {
    Write-Host "❌ GitHub CLI (gh) not installed" -ForegroundColor Red
    Write-Host ""
    Write-Host "Install it from: https://cli.github.com/" -ForegroundColor Yellow
    Write-Host "Or use winget: winget install --id GitHub.cli" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Alternative: Delete artifacts manually in GitHub web UI" -ForegroundColor Cyan
    Write-Host "URL: https://github.com/$repo/actions" -ForegroundColor White
    exit 1
}

Write-Host "✅ GitHub CLI found" -ForegroundColor Green
Write-Host ""

# Check authentication
Write-Host "Checking GitHub authentication..." -ForegroundColor Yellow
$authStatus = gh auth status 2>&1

if ($LASTEXITCODE -ne 0) {
    Write-Host "Not authenticated. Logging in..." -ForegroundColor Yellow
    gh auth login
}

Write-Host "✅ Authenticated" -ForegroundColor Green
Write-Host ""

# Calculate cutoff date
$cutoffDate = (Get-Date).AddDays(-$daysToKeep)
Write-Host "Deleting artifacts older than: $($cutoffDate.ToString('yyyy-MM-dd'))" -ForegroundColor Yellow
Write-Host ""

# List artifacts
Write-Host "Fetching artifacts..." -ForegroundColor Yellow
$artifacts = gh api "/repos/$repo/actions/artifacts" --jq '.artifacts[]' | ConvertFrom-Json

if ($artifacts.Count -eq 0) {
    Write-Host "No artifacts found" -ForegroundColor Green
    exit 0
}

Write-Host "Found $($artifacts.Count) total artifacts" -ForegroundColor White
Write-Host ""

# Filter old artifacts
$oldArtifacts = $artifacts | Where-Object { 
    $createdDate = [DateTime]::Parse($_.created_at)
    $createdDate -lt $cutoffDate
}

if ($oldArtifacts.Count -eq 0) {
    Write-Host "✅ No old artifacts to delete" -ForegroundColor Green
    Write-Host ""
    
    # Show current storage usage
    $totalSize = ($artifacts | Measure-Object -Property size_in_bytes -Sum).Sum
    $totalSizeMB = [math]::Round($totalSize / 1MB, 2)
    
    Write-Host "Current artifact storage usage:" -ForegroundColor Cyan
    Write-Host "  Total artifacts: $($artifacts.Count)" -ForegroundColor White
    Write-Host "  Total size: $totalSizeMB MB" -ForegroundColor White
    Write-Host ""
    
    exit 0
}

Write-Host "Found $($oldArtifacts.Count) artifacts to delete" -ForegroundColor Yellow
Write-Host ""

# Calculate space to be freed
$spaceToFree = ($oldArtifacts | Measure-Object -Property size_in_bytes -Sum).Sum
$spaceToFreeMB = [math]::Round($spaceToFree / 1MB, 2)

Write-Host "Will free up: $spaceToFreeMB MB" -ForegroundColor Cyan
Write-Host ""

# Ask for confirmation
Write-Host "Delete these artifacts? (Y/N): " -ForegroundColor Yellow -NoNewline
$confirm = Read-Host

if ($confirm -ne 'Y' -and $confirm -ne 'y') {
    Write-Host "Cancelled" -ForegroundColor Red
    exit 0
}

Write-Host ""
Write-Host "Deleting artifacts..." -ForegroundColor Yellow

$deletedCount = 0
$failedCount = 0

foreach ($artifact in $oldArtifacts) {
    $createdDate = [DateTime]::Parse($artifact.created_at).ToString('yyyy-MM-dd HH:mm')
    $sizeMB = [math]::Round($artifact.size_in_bytes / 1MB, 2)
    
    Write-Host "  Deleting: $($artifact.name) ($createdDate, $sizeMB MB)..." -ForegroundColor Gray
    
    try {
        gh api --method DELETE "/repos/$repo/actions/artifacts/$($artifact.id)" | Out-Null
        
        if ($LASTEXITCODE -eq 0) {
            $deletedCount++
            Write-Host "    ✅ Deleted" -ForegroundColor Green
        } else {
            $failedCount++
            Write-Host "    ❌ Failed" -ForegroundColor Red
        }
    } catch {
        $failedCount++
        Write-Host "    ❌ Error: $($_.Exception.Message)" -ForegroundColor Red
    }
}

Write-Host ""
Write-Host "=========================================" -ForegroundColor Green
Write-Host "Cleanup Complete!" -ForegroundColor Green
Write-Host "=========================================" -ForegroundColor Green
Write-Host ""
Write-Host "✅ Deleted: $deletedCount artifacts" -ForegroundColor Green
Write-Host "❌ Failed: $failedCount artifacts" -ForegroundColor Red
Write-Host "💾 Freed: $spaceToFreeMB MB" -ForegroundColor Cyan
Write-Host ""

# Show remaining artifacts
$remainingArtifacts = gh api "/repos/$repo/actions/artifacts" --jq '.artifacts[]' | ConvertFrom-Json
$remainingSize = ($remainingArtifacts | Measure-Object -Property size_in_bytes -Sum).Sum
$remainingSizeMB = [math]::Round($remainingSize / 1MB, 2)

Write-Host "Remaining artifact storage:" -ForegroundColor Cyan
Write-Host "  Artifacts: $($remainingArtifacts.Count)" -ForegroundColor White
Write-Host "  Size: $remainingSizeMB MB" -ForegroundColor White
Write-Host ""

Write-Host "You can now retry your deployment!" -ForegroundColor Green
Write-Host ""
