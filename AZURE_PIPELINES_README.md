# 🔄 Azure DevOps Pipelines - TogoSolidarity

> **Current setup:** Azure DevOps currently runs the unified CI/build/deploy definition in `azure-pipelines.yml`. The former split API and Blazor pipeline YAMLs have been removed. The setup instructions below describe the older split-pipeline approach and are retained only as historical notes; do not create or select those removed definitions.

This document describes a previous two-pipeline deployment setup.

---

## 📋 **Pipeline Overview**

### **1. API Deployment Pipeline**
- **File**: `azure-pipelines-api.yml`
- **Pipeline Name**: `API - Azure App Service Deployment`
- **Target**: Azure App Service (togosolidariteapi-f5cbhnd0azcdages)
- **Trigger**: Changes to API, Application, Infrastructure, or Domain projects
- **Deployment**: Azure App Service (Web App)

### **2. Blazor WebAssembly Deployment Pipeline**
- **File**: `azure-pipelines-web.yml`
- **Pipeline Name**: `Blazor WebAssembly - Static Web App Deployment`
- **Target**: Azure Static Web App (togosolidaritenewweb)
- **Trigger**: Changes to Domain, Core, or Web projects
- **Deployment**: Azure Static Web App

---

## 🎯 **Pipeline Triggers**

### **API Pipeline** (`azure-pipelines-api.yml`)
Triggers on changes to:
- ✅ `TogolesAssociationSystem.API/**`
- ✅ `TogoleseAssociationSystem.Application/**`
- ✅ `TogoleseAssociationSystem.Infrastructure/**`
- ✅ `TogoleseAssociationSystem.Domain/**`
- ❌ Excludes `TogoleseSolidarity.Web/**`

### **Blazor Pipeline** (`azure-pipelines-web.yml`)
Triggers on changes to:
- ✅ `TogoleseAssociationSystem.Domain/**`
- ✅ `TogoleseAssociationSystem.Core/**`
- ✅ `TogoleseSolidarity.Web/**`

---

## 🚀 **Setting Up Pipelines in Azure DevOps**

### **Step 1: Create API Pipeline**

1. Go to Azure DevOps: https://dev.azure.com/AdjeteCloudSolution/TogoSolidarity

2. Navigate to: **Pipelines** → **New pipeline**

3. Select: **Azure Repos Git** → **TogoSolidarity** repository

4. Choose: **Existing Azure Pipelines YAML file**

5. Select: `azure-pipelines-api.yml`

6. Click: **Run** (or **Save**)

7. **Rename the pipeline**:
   - Click: **...** (three dots) → **Rename/move**
   - New name: `API - Azure App Service`

8. **Required Variables** (Settings → Variables):
   - `azureSubscription`: Azure service connection name
   - No secrets required (App Service connection handles auth)

### **Step 2: Create Blazor Pipeline**

1. Navigate to: **Pipelines** → **New pipeline**

2. Select: **Azure Repos Git** → **TogoSolidarity** repository

3. Choose: **Existing Azure Pipelines YAML file**

4. Select: `azure-pipelines-web.yml`

5. Click: **Run** (or **Save**)

6. **Rename the pipeline**:
   - Click: **...** (three dots) → **Rename/move**
   - New name: `Blazor WebAssembly - Static Web App`

7. **Required Variables** (Settings → Variables):
   - ✅ **`AZURE_STATIC_WEB_APPS_API_TOKEN`** (Secret)
     - Get from: Azure Portal → togosolidaritenewweb → Manage deployment token
     - Value: `5c5c1bd6468b366353ca8327f1b2f1ad84ee9eb6e72bc6e4749ab77ec5cc010606-ee593450-a2ed-4986-8ba6-64e7c946870300014210722d0d00`
     - ✅ Mark as **secret**

---

## 📊 **Pipeline Comparison**

| Feature | API Pipeline | Blazor Pipeline |
|---------|-------------|-----------------|
| **File** | `azure-pipelines-api.yml` | `azure-pipelines-web.yml` |
| **Target** | Azure App Service | Azure Static Web App |
| **Build** | .NET 8 Web API | Blazor WebAssembly |
| **Tests** | API + Infrastructure tests | Domain + Core + Web tests |
| **Artifact** | `api-drop` (ZIP) | `web-drop` (static files) |
| **Deployment** | `AzureWebApp@1` task | `AzureStaticWebApp@0` task |
| **Secrets** | None (uses service connection) | `AZURE_STATIC_WEB_APPS_API_TOKEN` |

---

## 🔧 **Modifying Pipelines**

### **Update API Pipeline**
```powershell
# Edit the file
code azure-pipelines-api.yml

# Commit and push
git add azure-pipelines-api.yml
git commit -m "Update API pipeline configuration"
git push origin master
```

### **Update Blazor Pipeline**
```powershell
# Edit the file
code azure-pipelines-web.yml

# Commit and push
git add azure-pipelines-web.yml
git commit -m "Update Blazor pipeline configuration"
git push origin master
```

---

## 🎯 **When Each Pipeline Runs**

### **Scenario 1: Update API Code**
```
Modified files: TogolesAssociationSystem.API/Controllers/MemberController.cs
Result: ✅ API Pipeline runs | ❌ Blazor Pipeline skipped
```

### **Scenario 2: Update Blazor UI**
```
Modified files: TogoleseSolidarity.Web/Pages/Index.razor
Result: ❌ API Pipeline skipped | ✅ Blazor Pipeline runs
```

### **Scenario 3: Update Domain Models**
```
Modified files: TogoleseAssociationSystem.Domain/Entities/Member.cs
Result: ✅ API Pipeline runs | ✅ Blazor Pipeline runs
```

### **Scenario 4: Update Core (Shared Logic)**
```
Modified files: TogoleseAssociationSystem.Core/Auth/AuthService.cs
Result: ❌ API Pipeline skipped | ✅ Blazor Pipeline runs
```

---

## 🔍 **Pipeline Build Numbers**

Both pipelines use date-based build numbers:

- **API Pipeline**: `API-20260416.1`, `API-20260416.2`, etc.
- **Blazor Pipeline**: `Blazor-WASM-20260416.1`, `Blazor-WASM-20260416.2`, etc.

This makes it easy to identify which deployment came from which pipeline and when.

---

## 📝 **Required Pipeline Variables**

### **API Pipeline** (`azure-pipelines-api.yml`)
| Variable | Type | Required | Default Value |
|----------|------|----------|---------------|
| `azureSubscription` | Plain text | ✅ | `TogoSolidarityServiceConnection` |
| `webAppName` | Plain text | ✅ | `togosolidariteapi-f5cbhnd0azcdages` |

### **Blazor Pipeline** (`azure-pipelines-web.yml`)
| Variable | Type | Required | Where to Get |
|----------|------|----------|--------------|
| `AZURE_STATIC_WEB_APPS_API_TOKEN` | Secret | ✅ | Azure Portal → togosolidaritenewweb → Manage deployment token |
| `azureSubscription` | Plain text | ✅ | `TogoSolidarityServiceConnection` |
| `staticWebAppName` | Plain text | ✅ | `togosolidaritenewweb` |

---

## 🛠️ **Troubleshooting**

### Issue: Both pipelines run when updating Domain project
**Expected**: This is correct! Domain is shared by both API and Blazor.

**If you want to prevent this**:
- Create separate domain libraries for API and Blazor
- Or accept that both pipelines run (recommended)

### Issue: Pipeline doesn't trigger automatically
**Check**:
1. File paths match the trigger configuration
2. You're pushing to the `master` branch
3. Pipeline is not paused or disabled

### Issue: "Service connection not found"
**Fix**:
1. Go to Project Settings → Service connections
2. Create new service connection: **Azure Resource Manager**
3. Name it: `TogoSolidarityServiceConnection`
4. Grant access to all pipelines

---

## 📚 **Additional Documentation**

- **API Deployment**: See `TogolesAssociationSystem.API/README.md`
- **Blazor Deployment**: See `DEPLOYMENT_CHECKLIST.md`
- **Static Web App Setup**: See `.github/STATIC_WEB_APP_DEPLOYMENT_FIX.md`

---

## ✅ **Quick Checklist**

- [ ] API pipeline created and named correctly
- [ ] Blazor pipeline created and named correctly
- [ ] `AZURE_STATIC_WEB_APPS_API_TOKEN` variable added (secret)
- [ ] Service connection `TogoSolidarityServiceConnection` configured
- [ ] Both pipelines tested with manual run
- [ ] Trigger paths verified

---

**Last Updated**: 2026-04-16
**Maintained By**: Development Team
