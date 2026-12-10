# 🚨 Azure Auto-Generated Workflow - Artifact Storage Fix

## The Problem

Azure created a default workflow when you set up deployment:
- **File:** `.github/workflows/master_togolesesolidarityapi(live).yml`
- **Issue:** Uses artifacts → **1116 files** → Storage quota exceeded ❌

```yaml
build:
  - Upload artifact (1116 files) ❌ QUOTA EXCEEDED!
deploy:
  - Download artifact
  - Deploy
```

## ✅ Solution: Direct Deployment

Refactored workflow that deploys without artifacts:
- **File:** `.github/workflows/master_togolesesolidarityapi-direct.yml`
- **Benefit:** No artifacts → No quota issues ✅

```yaml
build-and-deploy:
  - Build
  - Deploy directly ✅ No artifact storage!
```

## 🚀 Quick Fix

### Option 1: Use the Script (Recommended)

```powershell
.\switch-azure-workflow.ps1
```

This will:
1. ✅ Backup old workflow
2. ✅ Replace with direct deployment version
3. ✅ Commit and push
4. ✅ Deployment starts automatically

### Option 2: Manual Replacement

1. **Delete old workflow:**
```powershell
Remove-Item ".github/workflows/master_togolesesolidarityapi(live).yml"
```

2. **Rename new workflow:**
```powershell
Rename-Item ".github/workflows/master_togolesesolidarityapi-direct.yml" `
            ".github/workflows/master_togolesesolidarityapi(live).yml"
```

3. **Commit and push:**
```powershell
git add .github/workflows/
git commit -m "fix: Azure workflow - direct deployment (no artifacts)"
git push origin master
```

## 📊 Before vs After

### Before (Auto-Generated - With Artifacts)

```yaml
jobs:
  build:
    runs-on: windows-latest
    steps:
      - Build
      - Publish to ${{env.DOTNET_ROOT}}/myapp
      - Upload artifact: .net-app (1116 files) ❌
  
  deploy:
    needs: build
    steps:
      - Download artifact: .net-app
      - Deploy to Azure
```

**Issues:**
- ❌ Creates artifact with 1116 files
- ❌ Hits storage quota
- ❌ Slower (2 jobs, upload/download)

### After (Refactored - Direct Deployment)

```yaml
jobs:
  build-and-deploy:
    runs-on: windows-latest
    steps:
      - Build
      - Publish to ./publish-output
      - Remove unnecessary files (PDB, XML)
      - Deploy directly to Azure ✅
```

**Benefits:**
- ✅ No artifacts created
- ✅ No storage quota issues
- ✅ Faster deployment (single job)
- ✅ Cleaner (removes debug symbols)

## 🔍 What Changed

### Build Step
**Before:**
```yaml
- name: dotnet publish
  run: dotnet publish -c Release -o "${{env.DOTNET_ROOT}}/myapp"
```

**After:**
```yaml
- name: Publish with dotnet
  run: dotnet publish -c Release -o ./publish-output

- name: Remove unnecessary files
  run: |
    Remove-Item ./publish-output/*.pdb -Force
    Remove-Item ./publish-output/*.xml -Force
    # Shows deployment size
```

### Deploy Step
**Before:**
```yaml
- name: Download artifact from build job
  uses: actions/download-artifact@v4
  with:
    name: .net-app

- name: Deploy to Azure Web App
  uses: azure/webapps-deploy@v3
  with:
    package: .  # Downloaded artifact location
```

**After:**
```yaml
# No download step needed!

- name: Deploy to Azure Web App
  uses: azure/webapps-deploy@v3
  with:
    package: ./publish-output  # Direct from build
```

## 💡 Why This Works

### Azure's Default Approach (Artifacts)
```
Purpose: Separate build and deploy for reusability
Use Case: Deploy to multiple environments from single build

Your Case: Single environment → Don't need artifacts!
```

### Direct Deployment Approach
```
Purpose: Simple, fast deployment
Use Case: Single deployment target (your scenario)

Result: 
  - Build once
  - Deploy immediately
  - No intermediate storage ✅
```

## ⚡ Key Differences from Other Workflows

You now have **multiple** deployment workflows:

### 1. `deploy-api-direct.yml` (Manual trigger)
```yaml
on:
  workflow_dispatch:
  push:
    paths: ['TogolesAssociationSystem.API/**']
```
- Triggered by API code changes
- Manual dispatch option

### 2. `master_togolesesolidarityapi(live).yml` (Azure default)
```yaml
on:
  push:
    branches: [master]
  workflow_dispatch:
```
- Triggered by any push to master
- Azure auto-generated

**Problem:** Both deploy on push to master → **Duplicate deployments!**

## ⚠️ Recommendation: Choose One Workflow

### Option A: Use Azure Default (After refactoring)
Keep: `master_togolesesolidarityapi(live).yml`
Delete: `deploy-api-direct.yml`

**Pros:**
- ✅ Azure-managed
- ✅ Deploys to 'live' slot
- ✅ Simple

### Option B: Use Custom Workflow
Keep: `deploy-api-direct.yml`
Delete: `master_togolesesolidarityapi(live).yml`

**Pros:**
- ✅ Path-based triggers (only deploys when API changes)
- ✅ More control
- ✅ Environment configuration

### Option C: Keep Both (Not recommended)

If you keep both:
- Update one to deploy to a different slot
- Or use different trigger conditions

## 🎯 Recommended Action Plan

1. **Fix the Azure workflow now:**
```powershell
.\switch-azure-workflow.ps1
```

2. **Choose your preferred workflow:**
   - **Option A:** Keep Azure's (simpler)
   - **Option B:** Keep custom (more control)

3. **Delete the other one:**
```powershell
# If keeping Azure's:
Remove-Item ".github/workflows/deploy-api-direct.yml"

# OR if keeping custom:
Remove-Item ".github/workflows/master_togolesesolidarityapi(live).yml"
```

4. **Commit:**
```powershell
git add .github/workflows/
git commit -m "Consolidate to single deployment workflow"
git push origin master
```

## ✅ Verification

After switching:

1. **Check GitHub Actions:**
   - Go to: https://github.com/adjeteGuru/TogolesAssociationSystem/actions

2. **Look for:**
   - ✅ Single job: "build-and-deploy"
   - ❌ No "Upload artifact" step
   - ❌ No "Download artifact" step

3. **Test deployment:**
   - Push a change
   - Should deploy without quota error ✅

## 🆘 If Still Getting Errors

### Error: "Artifact quota exceeded"

**Cause:** Old workflow is still running

**Fix:**
1. Go to: https://github.com/adjeteGuru/TogolesAssociationSystem/actions
2. Find the failing workflow
3. Click "Cancel workflow"
4. Make sure new workflow file is committed

### Error: "Workflow not found"

**Cause:** Workflow file name mismatch

**Fix:**
```powershell
# Check what workflows exist
Get-ChildItem ".github/workflows/*.yml"

# Ensure correct name
Rename-Item ".github/workflows/master_togolesesolidarityapi-direct.yml" `
            ".github/workflows/master_togolesesolidarityapi(live).yml"
```

## 📝 Summary

| Aspect | Before | After |
|--------|--------|-------|
| **Artifact Storage** | 1116 files (~100 MB) | 0 files ✅ |
| **Quota Issues** | Yes ❌ | No ✅ |
| **Jobs** | 2 (build, deploy) | 1 (build-and-deploy) ✅ |
| **Speed** | ~5-7 min | ~3-5 min ✅ |
| **Maintenance** | Complex | Simple ✅ |

---

## 🚀 Quick Commands

```powershell
# Switch to direct deployment
.\switch-azure-workflow.ps1

# Verify change
Get-Content ".github/workflows/master_togolesesolidarityapi(live).yml"

# Should see: "build-and-deploy" job (not "build" and "deploy")
```

**Your Azure workflow will now deploy directly without artifacts!** ✅
