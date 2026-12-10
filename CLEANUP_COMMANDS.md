# 🧹 Quick Cleanup Commands - TogoSolidarity

Run these commands in PowerShell to clean up unused files.

---

## 🚀 **Option 1: One-Command Full Cleanup**

Copy and paste this entire block:

```powershell
# === FULL REPOSITORY CLEANUP ===
Write-Host "Starting cleanup..." -ForegroundColor Cyan

$deletedCount = 0

# 1. Delete GitHub Workflows directory
if (Test-Path ".github\workflows") {
    Remove-Item -Path ".github\workflows" -Recurse -Force
    Write-Host "[DELETED] .github\workflows\" -ForegroundColor Red
    $deletedCount++
}

# 2. Delete old workflow documentation
$oldDocs = @(
    ".github\WORKFLOWS_FIXED.md",
    ".github\WORKFLOWS_SIMPLIFIED.md",
    ".github\WORKFLOWS_QUICK_REFERENCE.md",
    ".github\WORKFLOWS_SETUP_COMPLETE.md",
    ".github\ARTIFACT_STORAGE_SOLUTION.md",
    ".github\COMPLETE_ARTIFACT_FIX.md",
    ".github\AZURE_WORKFLOW_FIX.md",
    ".github\BUILD_FAILURE_FIX.md",
    ".github\AZURE_DEPLOYMENT_FIX.md",
    ".github\BLAZOR_404_FIX.md",
    ".github\SETUP_CHECKLIST.md"
)

foreach ($file in $oldDocs) {
    if (Test-Path $file) {
        Remove-Item -Path $file -Force
        Write-Host "[DELETED] $file" -ForegroundColor Red
        $deletedCount++
    }
}

# 3. Delete obsolete setup scripts
$obsoleteScripts = @(
    "switch-both-workflows.ps1",
    "commit-workflows.ps1",
    "fix-azure-deployment.ps1",
    "deploy-cors-fix.ps1",
    "setup-azure-static-web-app.ps1",
    "verify-repo-structure.ps1"
)

foreach ($script in $obsoleteScripts) {
    if (Test-Path $script) {
        Remove-Item -Path $script -Force
        Write-Host "[DELETED] $script" -ForegroundColor Red
        $deletedCount++
    }
}

Write-Host ""
Write-Host "Cleanup complete! Deleted $deletedCount item(s)" -ForegroundColor Green
Write-Host ""
Write-Host "Review changes:" -ForegroundColor Yellow
Write-Host "  git status" -ForegroundColor Gray
Write-Host ""
Write-Host "Commit changes:" -ForegroundColor Yellow
Write-Host "  git add -A" -ForegroundColor Gray
Write-Host "  git commit -m `"Cleanup: Remove unused pipelines, docs, and scripts`"" -ForegroundColor Gray
Write-Host "  git push origin master" -ForegroundColor Gray
```

---

## 🎯 **Option 2: Step-by-Step Cleanup**

### **Step 1: Delete GitHub Workflows** (if using Azure DevOps only)
```powershell
if (Test-Path ".github\workflows") {
    Remove-Item -Path ".github\workflows" -Recurse -Force
    Write-Host "GitHub workflows deleted" -ForegroundColor Green
}
```

### **Step 2: Delete Old Documentation**
```powershell
Remove-Item -Path ".github\WORKFLOWS_FIXED.md" -Force -ErrorAction SilentlyContinue
Remove-Item -Path ".github\WORKFLOWS_SIMPLIFIED.md" -Force -ErrorAction SilentlyContinue
Remove-Item -Path ".github\WORKFLOWS_QUICK_REFERENCE.md" -Force -ErrorAction SilentlyContinue
Remove-Item -Path ".github\WORKFLOWS_SETUP_COMPLETE.md" -Force -ErrorAction SilentlyContinue
Remove-Item -Path ".github\ARTIFACT_STORAGE_SOLUTION.md" -Force -ErrorAction SilentlyContinue
Remove-Item -Path ".github\COMPLETE_ARTIFACT_FIX.md" -Force -ErrorAction SilentlyContinue
Remove-Item -Path ".github\AZURE_WORKFLOW_FIX.md" -Force -ErrorAction SilentlyContinue
Remove-Item -Path ".github\BUILD_FAILURE_FIX.md" -Force -ErrorAction SilentlyContinue
Remove-Item -Path ".github\AZURE_DEPLOYMENT_FIX.md" -Force -ErrorAction SilentlyContinue
Remove-Item -Path ".github\BLAZOR_404_FIX.md" -Force -ErrorAction SilentlyContinue
Remove-Item -Path ".github\SETUP_CHECKLIST.md" -Force -ErrorAction SilentlyContinue

Write-Host "Old documentation deleted" -ForegroundColor Green
```

### **Step 3: Delete Obsolete Scripts**
```powershell
Remove-Item -Path "switch-both-workflows.ps1" -Force -ErrorAction SilentlyContinue
Remove-Item -Path "commit-workflows.ps1" -Force -ErrorAction SilentlyContinue
Remove-Item -Path "fix-azure-deployment.ps1" -Force -ErrorAction SilentlyContinue
Remove-Item -Path "deploy-cors-fix.ps1" -Force -ErrorAction SilentlyContinue
Remove-Item -Path "setup-azure-static-web-app.ps1" -Force -ErrorAction SilentlyContinue
Remove-Item -Path "verify-repo-structure.ps1" -Force -ErrorAction SilentlyContinue

Write-Host "Obsolete scripts deleted" -ForegroundColor Green
```

### **Step 4: Commit Changes**
```powershell
git status
git add -A
git commit -m "Cleanup: Remove unused pipelines, obsolete docs, and old scripts"
git push origin master
```

---

## 📋 **Files That Will Be DELETED**

### **GitHub Workflows** (if exists)
- `.github/workflows/deploy-api.yml`
- `.github/workflows/ci-pipeline.yml`
- `.github/workflows/build-test.yml`
- All other files in `.github/workflows/`

### **Old Documentation**
- `.github/WORKFLOWS_FIXED.md`
- `.github/WORKFLOWS_SIMPLIFIED.md`
- `.github/WORKFLOWS_QUICK_REFERENCE.md`
- `.github/WORKFLOWS_SETUP_COMPLETE.md`
- `.github/ARTIFACT_STORAGE_SOLUTION.md`
- `.github/COMPLETE_ARTIFACT_FIX.md`
- `.github/AZURE_WORKFLOW_FIX.md`
- `.github/BUILD_FAILURE_FIX.md`
- `.github/AZURE_DEPLOYMENT_FIX.md`
- `.github/BLAZOR_404_FIX.md`
- `.github/SETUP_CHECKLIST.md`

### **Obsolete Scripts**
- `switch-both-workflows.ps1`
- `commit-workflows.ps1`
- `fix-azure-deployment.ps1`
- `deploy-cors-fix.ps1`
- `setup-azure-static-web-app.ps1`
- `verify-repo-structure.ps1`

---

## ✅ **Files That Will Be KEPT**

### **Active Pipelines**
- ✅ `azure-pipelines-api.yml`
- ✅ `azure-pipelines-web.yml`

### **Current Documentation**
- ✅ `README.md`
- ✅ `AZURE_PIPELINES_README.md`
- ✅ `PIPELINE_RENAMING_SUMMARY.md`
- ✅ `DEPLOYMENT_CHECKLIST.md`
- ✅ `REPOSITORY_CLEANUP_GUIDE.md`
- ✅ `CLEANUP_COMMANDS.md` (this file)
- ✅ `.github/STATIC_WEB_APP_DEPLOYMENT_FIX.md`
- ✅ `.github/STATIC_WEB_APP_CONFIGURATION.md`
- ✅ `.github/LOCAL_DEVELOPMENT_SETUP.md`
- ✅ `.github/APPSETTINGS_PRODUCTION_GUIDE.md`
- ✅ `.github/copilot-instructions.md`

### **Useful Scripts**
- ✅ `cleanup-unused-pipelines.ps1`
- ✅ `setup-static-web-app-deployment.ps1`
- ✅ `create-static-web-app.ps1`

---

## 📊 **Expected Results**

### **Before Cleanup**
```
Total files in repo: ~150+
Documentation files: ~25
PowerShell scripts: ~15
Pipeline files: ~8
```

### **After Cleanup**
```
Total files in repo: ~120
Documentation files: ~12 (relevant only)
PowerShell scripts: ~5 (active only)
Pipeline files: 2 (Azure DevOps only)
```

**Reduction**: ~30 files removed (obsolete/redundant)

---

## ⚠️ **Before Running Cleanup**

1. **Make sure you're on master branch**:
   ```powershell
   git checkout master
   git pull origin master
   ```

2. **Create a backup branch** (optional):
   ```powershell
   git checkout -b pre-cleanup-backup
   git checkout master
   ```

3. **Verify Azure DevOps pipelines are working**:
   - API pipeline: Deployed successfully
   - Blazor pipeline: Deployed successfully

---

## 🚀 **Ready to Clean?**

Run the "Option 1: One-Command Full Cleanup" above and you're done!

---

**After cleanup, commit with this message:**
```
Cleanup: Remove unused pipelines and obsolete documentation

Summary:
- Removed GitHub workflows (using Azure DevOps instead)
- Deleted old workflow documentation (superseded by Azure pipelines)
- Cleaned up one-time setup and fix scripts
- Kept active Azure DevOps pipelines and current documentation

Active pipelines:
- azure-pipelines-api.yml (API deployment)
- azure-pipelines-web.yml (Blazor WebAssembly deployment)

This cleanup reduces repository size and eliminates confusion about which
pipelines and documentation are currently in use.
```
