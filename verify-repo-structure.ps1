# Verify Repository Structure for GitHub Actions
# This script checks if all required files exist for the workflows

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Repository Structure Verification" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

$currentBranch = git branch --show-current
Write-Host "Current branch: $currentBranch" -ForegroundColor Yellow
Write-Host ""

# Check for solution file
Write-Host "Checking for solution file..." -ForegroundColor Cyan
$solutionFiles = Get-ChildItem -Filter "*.sln" -Recurse -Depth 1
if ($solutionFiles.Count -gt 0) {
    Write-Host "✅ Found solution file(s):" -ForegroundColor Green
    $solutionFiles | ForEach-Object { Write-Host "   $($_.Name)" -ForegroundColor White }
} else {
    Write-Host "❌ No solution file found!" -ForegroundColor Red
}

Write-Host ""

# Check for API project
Write-Host "Checking for API project..." -ForegroundColor Cyan
$apiProjectPaths = @(
    "TogolesAssociationSystem.API\TogolesAssociationSystem.API.csproj",
    "TogoleseSolidarityAPI\TogoleseSolidarityAPI.csproj",
    "API\API.csproj"
)

$apiFound = $false
foreach ($path in $apiProjectPaths) {
    if (Test-Path $path) {
        Write-Host "✅ Found API project at: $path" -ForegroundColor Green
        $apiFound = $true
        $apiProjectPath = $path
        break
    }
}

if (-not $apiFound) {
    Write-Host "⚠️  API project not found at expected paths" -ForegroundColor Yellow
    Write-Host "Searching for API .csproj files..." -ForegroundColor Yellow
    $apiProjects = Get-ChildItem -Filter "*API*.csproj" -Recurse -Depth 2
    if ($apiProjects.Count -gt 0) {
        Write-Host "Found these API-related projects:" -ForegroundColor Yellow
        $apiProjects | ForEach-Object {
            $relativePath = $_.FullName.Replace("$PWD\", "")
            Write-Host "   $relativePath" -ForegroundColor White
        }
    } else {
        Write-Host "❌ No API .csproj files found!" -ForegroundColor Red
    }
}

Write-Host ""

# Check for Web project
Write-Host "Checking for Blazor Web project..." -ForegroundColor Cyan
$webProjectPaths = @(
    "TogoleseSolidarity.Web\TogoleseSolidarity.Web.csproj",
    "Web\Web.csproj"
)

$webFound = $false
foreach ($path in $webProjectPaths) {
    if (Test-Path $path) {
        Write-Host "✅ Found Web project at: $path" -ForegroundColor Green
        $webFound = $true
        break
    }
}

if (-not $webFound) {
    Write-Host "⚠️  Web project not found at expected paths" -ForegroundColor Yellow
    $webProjects = Get-ChildItem -Filter "*Web*.csproj" -Recurse -Depth 2
    if ($webProjects.Count -gt 0) {
        Write-Host "Found these Web-related projects:" -ForegroundColor Yellow
        $webProjects | ForEach-Object {
            $relativePath = $_.FullName.Replace("$PWD\", "")
            Write-Host "   $relativePath" -ForegroundColor White
        }
    }
}

Write-Host ""

# Check for Test project
Write-Host "Checking for Test projects..." -ForegroundColor Cyan
$testProjects = Get-ChildItem -Filter "*Test*.csproj" -Recurse -Depth 2
if ($testProjects.Count -gt 0) {
    Write-Host "✅ Found test project(s):" -ForegroundColor Green
    $testProjects | ForEach-Object {
        $relativePath = $_.FullName.Replace("$PWD\", "")
        Write-Host "   $relativePath" -ForegroundColor White
    }
} else {
    Write-Host "⚠️  No test projects found" -ForegroundColor Yellow
}

Write-Host ""

# List all .csproj files
Write-Host "All .csproj files in repository:" -ForegroundColor Cyan
$allProjects = Get-ChildItem -Filter "*.csproj" -Recurse -Depth 3
if ($allProjects.Count -gt 0) {
    $allProjects | ForEach-Object {
        $relativePath = $_.FullName.Replace("$PWD\", "").Replace("\", "/")
        Write-Host "   $relativePath" -ForegroundColor Gray
    }
} else {
    Write-Host "❌ No .csproj files found in repository!" -ForegroundColor Red
}

Write-Host ""

# Check git status
Write-Host "Git status:" -ForegroundColor Cyan
Write-Host "Untracked files:" -ForegroundColor Yellow
git ls-files --others --exclude-standard | Where-Object { $_ -like "*.csproj" } | ForEach-Object {
    Write-Host "   $_" -ForegroundColor White
}

Write-Host ""

# Summary and recommendations
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Summary & Recommendations" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host ""

if ($apiFound) {
    Write-Host "✅ API project structure looks good" -ForegroundColor Green
    Write-Host "   Workflow should use: $apiProjectPath" -ForegroundColor Gray
} else {
    Write-Host "❌ API project needs attention:" -ForegroundColor Red
    Write-Host "   1. Ensure .csproj file exists" -ForegroundColor Yellow
    Write-Host "   2. Commit it to the repository" -ForegroundColor Yellow
    Write-Host "   3. Update workflow with correct path" -ForegroundColor Yellow
}

Write-Host ""

if ($allProjects.Count -eq 0) {
    Write-Host "🚨 CRITICAL: No .csproj files found!" -ForegroundColor Red
    Write-Host ""
    Write-Host "Possible causes:" -ForegroundColor Yellow
    Write-Host "   1. .csproj files are in .gitignore (check .gitignore)" -ForegroundColor White
    Write-Host "   2. Files haven't been committed (run: git add **/*.csproj)" -ForegroundColor White
    Write-Host "   3. Wrong branch (check: git branch -a)" -ForegroundColor White
    Write-Host ""
    Write-Host "Quick fix:" -ForegroundColor Cyan
    Write-Host "   git add **/*.csproj" -ForegroundColor White
    Write-Host "   git commit -m 'Add project files'" -ForegroundColor White
    Write-Host "   git push" -ForegroundColor White
}

Write-Host ""
Write-Host "Run 'git status' to see untracked files" -ForegroundColor Cyan
Write-Host ""
