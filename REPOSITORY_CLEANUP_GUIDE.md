# 🧹 Repository Cleanup Guide

This guide helps you identify and remove unused pipeline files, old documentation, and obsolete scripts from your repository.

---

## 🎯 **Quick Cleanup**

Run the automated cleanup script:

```powershell
.\cleanup-unused-pipelines.ps1
```

This will:
1. Scan for all pipeline files
2. Categorize them (Azure DevOps, GitHub Workflows, Other)
3. Identify unused files
4. Offer to delete them (with confirmation)

---

## 📋 **Active Pipelines** (Keep These)

### **✅ Azure DevOps Pipelines**
| File | Purpose | Status |
|------|---------|--------|
| `azure-pipelines.yml` | Unified CI, build, and deployment pipeline | **ACTIVE — KEEP** |

---

## 🗑️ **Files to Delete**

### **Superseded Pipeline YAMLs** (Removed; use `azure-pipelines.yml`)
```
.github/workflows/          [REMOVED] - Legacy GitHub Actions attempts
azure-pipelines-api.yml      [REMOVED] - Superseded by unified pipeline
azure-pipelines-web.yml      [REMOVED] - Superseded by unified pipeline
azure-pipelines-templates/   [REMOVED] - No longer referenced by the active pipeline
```

The pipeline run currently used by Azure DevOps references `azure-pipelines.yml`. Keep that file and remove alternate definitions only after confirming they are not separately configured in Azure DevOps.

### **Old Azure Pipeline Files**
```
Root directory:
├── azure-pipelines.yml       [KEEP] - Current unified CI/deploy pipeline
├── azure-pipelines-old.yml   [DELETE if exists] - Backup/old version
└── .azure-pipelines.yml      [DELETE if exists] - Hidden old version
```

### **Obsolete Setup Scripts**
```
Root directory:
├── switch-both-workflows.ps1     [DELETE] - Was for switching between workflows
├── commit-workflows.ps1          [DELETE] - One-time setup script
├── fix-azure-deployment.ps1      [DELETE] - Issue already fixed
├── deploy-cors-fix.ps1           [DELETE] - Applied, no longer needed
├── setup-azure-static-web-app.ps1  [MAYBE DELETE] - One-time setup (but might be useful)
├── get-static-web-app-token.ps1  [KEEP] - Useful for regenerating tokens
└── verify-repo-structure.ps1     [KEEP] - Useful for validation
```

### **Old Documentation Files**
```
.github/
├── WORKFLOWS_FIXED.md              [DELETE] - Superseded by AZURE_PIPELINES_README.md
├── WORKFLOWS_SIMPLIFIED.md         [DELETE] - Old workflow documentation
├── WORKFLOWS_QUICK_REFERENCE.md    [DELETE] - Now using Azure pipelines
├── WORKFLOWS_SETUP_COMPLETE.md     [DELETE] - Setup already done
├── ARTIFACT_STORAGE_SOLUTION.md    [DELETE] - Issue resolved
├── COMPLETE_ARTIFACT_FIX.md        [DELETE] - Fix already applied
├── AZURE_WORKFLOW_FIX.md           [DELETE] - Fix already applied
├── BUILD_FAILURE_FIX.md            [DELETE] - Issue resolved
├── AZURE_DEPLOYMENT_FIX.md         [DELETE] - Fixed, use current docs
└── QUICK_FIX_STATIC_WEB_APP.md     [MAYBE KEEP] - Still useful reference
```

### **Duplicate/Superseded Documentation**
```
Root directory:
├── STATIC_WEB_APP_QUICK_FIX.md     [KEEP or MERGE] - Quick reference
├── .github/STATIC_WEB_APP_DEPLOYMENT_FIX.md  [KEEP] - Detailed guide
├── .github/STATIC_WEB_APP_CONFIGURATION.md   [KEEP] - Configuration reference
└── DEPLOYMENT_CHECKLIST.md         [KEEP] - Active deployment guide
```

---

## 🔍 **Identification Script**

To see all YAML files in your repo:

```powershell
# List all pipeline-related YAML files
Get-ChildItem -Path . -Include "*.yml","*.yaml" -Recurse -File | 
    Where-Object { 
        $_.FullName -notlike "*\node_modules\*" -and 
        $_.FullName -notlike "*\obj\*" -and 
        $_.FullName -notlike "*\bin\*" 
    } | 
    Select-Object Name, @{Name="Path";Expression={$_.FullName.Replace((Get-Location).Path + "\", "")}} |
    Format-Table -AutoSize
```

To list all PowerShell scripts:

```powershell
Get-ChildItem -Path . -Filter "*.ps1" -Recurse -Depth 1 -File |
    Select-Object Name, LastWriteTime |
    Sort-Object Name |
    Format-Table -AutoSize
```

---

## 🧹 **Manual Cleanup Steps**

### **Step 1: Delete GitHub Workflows Directory**

```powershell
# Check if GitHub workflows exist
if (Test-Path ".github\workflows") {
    # List files
    Get-ChildItem -Path ".github\workflows" -File
    
    # Delete the entire directory
    Remove-Item -Path ".github\workflows" -Recurse -Force
    Write-Host "GitHub workflows directory deleted" -ForegroundColor Green
} else {
    Write-Host "No GitHub workflows directory found" -ForegroundColor Yellow
}
```

### **Step 2: Delete Old Documentation**

```powershell
# List of old doc files to delete
$oldDocs = @(
    ".github\WORKFLOWS_FIXED.md",
    ".github\WORKFLOWS_SIMPLIFIED.md",
    ".github\WORKFLOWS_QUICK_REFERENCE.md",
    ".github\WORKFLOWS_SETUP_COMPLETE.md",
    ".github\ARTIFACT_STORAGE_SOLUTION.md",
    ".github\COMPLETE_ARTIFACT_FIX.md",
    ".github\AZURE_WORKFLOW_FIX.md",
    ".github\BUILD_FAILURE_FIX.md",
    ".github\AZURE_DEPLOYMENT_FIX.md"
)

foreach ($file in $oldDocs) {
    if (Test-Path $file) {
        Remove-Item -Path $file -Force
        Write-Host "Deleted: $file" -ForegroundColor Red
    }
}
```

### **Step 3: Delete Obsolete Scripts**

```powershell
# List of obsolete scripts
$obsoleteScripts = @(
    "switch-both-workflows.ps1",
    "commit-workflows.ps1",
    "fix-azure-deployment.ps1",
    "deploy-cors-fix.ps1"
)

foreach ($script in $obsoleteScripts) {
    if (Test-Path $script) {
        Remove-Item -Path $script -Force
        Write-Host "Deleted: $script" -ForegroundColor Red
    }
}
```

---

## ✅ **Files to KEEP**

### **Active Pipeline Files**
- ✅ `azure-pipelines-api.yml` - API deployment
- ✅ `azure-pipelines-web.yml` - Blazor deployment

### **Active Documentation**
- ✅ `AZURE_PIPELINES_README.md` - Main pipeline documentation
- ✅ `PIPELINE_RENAMING_SUMMARY.md` - Pipeline organization guide
- ✅ `DEPLOYMENT_CHECKLIST.md` - Deployment steps
- ✅ `.github/STATIC_WEB_APP_DEPLOYMENT_FIX.md` - Static Web App setup
- ✅ `.github/STATIC_WEB_APP_CONFIGURATION.md` - Configuration details
- ✅ `REPOSITORY_CLEANUP_GUIDE.md` - This file

### **Useful Scripts**
- ✅ `cleanup-unused-pipelines.ps1` - This cleanup script
- ✅ `setup-static-web-app-deployment.ps1` - Token retrieval
- ✅ `create-static-web-app.ps1` - Quick Static Web App creation
- ✅ `get-static-web-app-token.ps1` (if exists) - Token regeneration
- ✅ `verify-repo-structure.ps1` (if exists) - Structure validation

### **Configuration Files**
- ✅ `.gitignore`
- ✅ `.editorconfig`
- ✅ `README.md`
- ✅ All `appsettings*.json` files

---

## 🚀 **Complete Cleanup Script**

For a full automated cleanup:

```powershell
# Full Repository Cleanup Script
Write-Host "Starting full repository cleanup..." -ForegroundColor Cyan

# 1. Delete GitHub Workflows
if (Test-Path ".github\workflows") {
    Remove-Item -Path ".github\workflows" -Recurse -Force
    Write-Host "[DELETED] .github\workflows\" -ForegroundColor Red
}

# 2. Delete old documentation
$oldDocs = @(
    ".github\WORKFLOWS_FIXED.md",
    ".github\WORKFLOWS_SIMPLIFIED.md",
    ".github\WORKFLOWS_QUICK_REFERENCE.md",
    ".github\WORKFLOWS_SETUP_COMPLETE.md",
    ".github\ARTIFACT_STORAGE_SOLUTION.md",
    ".github\COMPLETE_ARTIFACT_FIX.md",
    ".github\AZURE_WORKFLOW_FIX.md",
    ".github\BUILD_FAILURE_FIX.md",
    ".github\AZURE_DEPLOYMENT_FIX.md"
)

foreach ($file in $oldDocs) {
    if (Test-Path $file) {
        Remove-Item -Path $file -Force
        Write-Host "[DELETED] $file" -ForegroundColor Red
    }
}

# 3. Delete obsolete scripts
$obsoleteScripts = @(
    "switch-both-workflows.ps1",
    "commit-workflows.ps1",
    "fix-azure-deployment.ps1",
    "deploy-cors-fix.ps1"
)

foreach ($script in $obsoleteScripts) {
    if (Test-Path $script) {
        Remove-Item -Path $script -Force
        Write-Host "[DELETED] $script" -ForegroundColor Red
    }
}

Write-Host ""
Write-Host "Cleanup complete! Review changes with: git status" -ForegroundColor Green
Write-Host ""
Write-Host "To commit:" -ForegroundColor Yellow
Write-Host "  git add -A" -ForegroundColor Gray
Write-Host "  git commit -m `"Cleanup: Remove unused pipelines and documentation`"" -ForegroundColor Gray
Write-Host "  git push origin master" -ForegroundColor Gray
```

---

## 📊 **Before & After**

### **Before Cleanup**
```
Repository root:
├── azure-pipelines-api.yml ✅
├── azure-pipelines-web.yml ✅
├── azure-pipelines.yml ❌
├── switch-both-workflows.ps1 ❌
├── commit-workflows.ps1 ❌
├── fix-azure-deployment.ps1 ❌
└── .github/
    ├── workflows/
    │   ├── deploy-api.yml ❌
    │   ├── ci-pipeline.yml ❌
    │   └── build-test.yml ❌
    ├── WORKFLOWS_FIXED.md ❌
    ├── WORKFLOWS_SIMPLIFIED.md ❌
    ├── ARTIFACT_STORAGE_SOLUTION.md ❌
    └── BUILD_FAILURE_FIX.md ❌
```

### **After Cleanup**
```
Repository root:
├── azure-pipelines-api.yml ✅
├── azure-pipelines-web.yml ✅
├── AZURE_PIPELINES_README.md ✅
├── DEPLOYMENT_CHECKLIST.md ✅
├── setup-static-web-app-deployment.ps1 ✅
├── create-static-web-app.ps1 ✅
└── .github/
    ├── STATIC_WEB_APP_DEPLOYMENT_FIX.md ✅
    └── STATIC_WEB_APP_CONFIGURATION.md ✅
```

**Result**: Clean, focused repository with only active pipelines and relevant documentation!

---

## ⚠️ **Safety Tips**

1. **Create a backup** before deleting:
   ```powershell
   git checkout -b cleanup-backup
   ```

2. **Review git status** before committing:
   ```powershell
   git status
   git diff
   ```

3. **Test pipelines** after cleanup to ensure nothing broke

4. **Keep one old workflow** in a backup branch if unsure:
   ```powershell
   git branch old-workflows-backup
   ```

---

## 📝 **Commit Message Template**

```
Cleanup: Remove unused pipelines and obsolete documentation

Changes:
- Deleted GitHub workflows directory (using Azure DevOps)
- Removed old pipeline documentation (superseded)
- Cleaned up one-time setup scripts
- Kept active Azure DevOps pipelines only

Active pipelines:
- azure-pipelines-api.yml (API deployment)
- azure-pipelines-web.yml (Blazor deployment)

Files kept for reference:
- AZURE_PIPELINES_README.md
- DEPLOYMENT_CHECKLIST.md
- Static Web App setup scripts
```

---

**Ready to clean up?** Run: `.\cleanup-unused-pipelines.ps1`
