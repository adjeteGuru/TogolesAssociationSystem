# ✅ Pipeline Renaming Complete

## Summary of Changes

Your Azure DevOps pipelines have been renamed and organized for clarity!

---

## 📋 **New Pipeline Files**

### **1. API Pipeline**
- **Old**: (Possibly didn't exist or was combined)
- **New File**: `azure-pipelines-api.yml`
- **Display Name**: `API - Azure App Service Deployment`
- **Build Number**: `API-YYYYMMDD.#` (e.g., `API-20260416.1`)
- **Stages**:
  - 📦 BUILD: API & Backend
  - 🚀 DEPLOY: Azure App Service

### **2. Blazor WebAssembly Pipeline**
- **Old File**: `azure-pipelines-web.yml`
- **New File**: Same (`azure-pipelines-web.yml`) - Content updated
- **Display Name**: `Blazor WebAssembly - Static Web App Deployment`
- **Build Number**: `Blazor-WASM-YYYYMMDD.#` (e.g., `Blazor-WASM-20260416.1`)
- **Stages**:
  - 📦 BUILD: Blazor WebAssembly
  - 🚀 DEPLOY: Azure Static Web App

---

## 🎯 **What You Need to Do in Azure DevOps**

### **Step 1: Create/Update API Pipeline**

1. Go to: https://dev.azure.com/AdjeteCloudSolution/TogoSolidarity/_build

2. **If API pipeline doesn't exist**:
   - Click: **New pipeline**
   - Select: **Azure Repos Git** → **TogoSolidarity**
   - Choose: **Existing Azure Pipelines YAML file**
   - Select: `/azure-pipelines-api.yml`
   - Click: **Save** (don't run yet)

3. **Rename the pipeline**:
   - Click: **...** (three dots) on the pipeline
   - Select: **Rename/move**
   - New name: `API - Azure App Service`
   - Click: **Save**

4. **Verify variables** (Edit pipeline → Variables):
   - `azureSubscription`: Should be `TogoSolidarityServiceConnection`
   - `webAppName`: Should be `togosolidariteapi-f5cbhnd0azcdages`

### **Step 2: Update Blazor Pipeline Name**

1. Find your existing Blazor pipeline (might be called "Publish Blazor WebAssembly" or similar)

2. **Rename it**:
   - Click: **...** (three dots)
   - Select: **Rename/move**
   - New name: `Blazor WebAssembly - Static Web App`
   - Click: **Save**

3. **Verify variables** (Edit pipeline → Variables):
   - ✅ `AZURE_STATIC_WEB_APPS_API_TOKEN` (should be marked as secret)
   - Value: Your deployment token from earlier setup

4. **Update pipeline path** (if needed):
   - Click: **Edit**
   - Click: **...** (three dots) → **Triggers**
   - Under **YAML**, verify path is `/azure-pipelines-web.yml`

---

## 📊 **Updated Pipeline Triggers**

### **API Pipeline** (`azure-pipelines-api.yml`)
```yaml
Triggers on changes to:
  ✅ TogolesAssociationSystem.API/**
  ✅ TogoleseAssociationSystem.Application/**
  ✅ TogoleseAssociationSystem.Infrastructure/**
  ✅ TogoleseAssociationSystem.Domain/**
  ❌ Excludes: TogoleseSolidarity.Web/**
```

**Example commits that trigger API pipeline**:
- Update `MemberController.cs`
- Update `MemberRepository.cs`
- Update `Member.cs` entity
- Update database migrations

### **Blazor Pipeline** (`azure-pipelines-web.yml`)
```yaml
Triggers on changes to:
  ✅ TogoleseAssociationSystem.Domain/**
  ✅ TogoleseAssociationSystem.Core/**
  ✅ TogoleseSolidarity.Web/**
```

**Example commits that trigger Blazor pipeline**:
- Update `Index.razor`
- Update `AuthService.cs`
- Update `Member.cs` entity (shares with API)

---

## 🎨 **New Visual Indicators**

Your pipeline runs will now show clear stage names:

### **API Pipeline Run**
```
API-20260416.1
└─ 📦 BUILD: API & Backend
   ├─ Install .NET 8 SDK
   ├─ Build Domain project
   ├─ Build Application project
   ├─ Build Infrastructure project
   ├─ Build API project
   ├─ Run API Tests
   └─ Publish API artifacts
└─ 🚀 DEPLOY: Azure App Service
   ├─ Download API artifacts
   └─ Deploy to Azure App Service
```

### **Blazor Pipeline Run**
```
Blazor-WASM-20260416.1
└─ 📦 BUILD: Blazor WebAssembly
   ├─ Install .NET 8 SDK
   ├─ Build Domain project
   ├─ Build Core project
   ├─ Build Web project
   ├─ Run Tests
   └─ Publish Web artifacts
└─ 🚀 DEPLOY: Azure Static Web App
   ├─ Download Web artifacts
   └─ Deploy to togosolidaritenewweb
```

---

## 📝 **Commit These Changes**

Now commit the renamed and new pipeline files:

```powershell
cd C:\Source\Repos\TogoSolidarity

# Check status
git status

# Add all pipeline-related files
git add azure-pipelines-api.yml
git add azure-pipelines-web.yml
git add AZURE_PIPELINES_README.md
git add PIPELINE_RENAMING_SUMMARY.md

# Commit with descriptive message
git commit -m "Refactor: Rename and organize Azure DevOps pipelines

- Created azure-pipelines-api.yml for API deployments
- Updated azure-pipelines-web.yml with clear naming
- Added AZURE_PIPELINES_README.md documentation
- Updated build number formats (API-YYYYMMDD, Blazor-WASM-YYYYMMDD)
- Added visual stage indicators (📦 BUILD, 🚀 DEPLOY)
- Configured separate trigger paths for each pipeline"

# Push to Azure DevOps
git push origin master
```

---

## ✅ **Verification Checklist**

After committing and setting up in Azure DevOps:

### **In Azure DevOps Portal**
- [ ] API pipeline exists with name: `API - Azure App Service`
- [ ] Blazor pipeline renamed to: `Blazor WebAssembly - Static Web App`
- [ ] Both pipelines point to correct YAML files
- [ ] `AZURE_STATIC_WEB_APPS_API_TOKEN` variable exists in Blazor pipeline (marked as secret)
- [ ] Service connection `TogoSolidarityServiceConnection` is configured

### **Test Triggers**
- [ ] Modify an API file → Only API pipeline runs
- [ ] Modify a Blazor file → Only Blazor pipeline runs
- [ ] Modify a Domain file → Both pipelines run

---

## 📚 **Updated Documentation**

The following files have been created/updated:

1. ✅ **`azure-pipelines-api.yml`** - New API deployment pipeline
2. ✅ **`azure-pipelines-web.yml`** - Updated Blazor deployment pipeline  
3. ✅ **`AZURE_PIPELINES_README.md`** - Complete pipeline documentation
4. ✅ **`PIPELINE_RENAMING_SUMMARY.md`** - This file
5. ✅ **`DEPLOYMENT_CHECKLIST.md`** - Updated to reference new pipeline names

---

## 🎯 **What This Solves**

**Before:**
- ❌ Unclear which pipeline does what
- ❌ Both pipelines might have generic names
- ❌ Hard to identify in build history
- ❌ No clear separation of concerns

**After:**
- ✅ Clear naming: `API - Azure App Service` vs `Blazor WebAssembly - Static Web App`
- ✅ Unique build numbers: `API-20260416.1` vs `Blazor-WASM-20260416.1`
- ✅ Visual stage indicators: 📦 BUILD, 🚀 DEPLOY
- ✅ Separate trigger paths (API changes won't trigger Blazor builds unnecessarily)
- ✅ Easy to identify in recent runs

---

## 🚀 **Next Steps**

1. **Commit the changes** (command above)
2. **Set up pipelines in Azure DevOps** (steps above)
3. **Test by making a small commit** to verify triggers work correctly
4. **Monitor first runs** of both pipelines with new names

---

**Questions?** Check `AZURE_PIPELINES_README.md` for detailed documentation!
