# 🚀 Azure Static Web App Deployment Fix - Complete Guide

## Target Static Web App: `togosolidaritenewweb`

---

## ✅ **Step 1: Get Your Static Web App Deployment Token**

### Method A: Azure Portal (Recommended)
1. Go to [Azure Portal](https://portal.azure.com)
2. Navigate to your Static Web App: **togosolidaritenewweb**
3. In the left menu: **Settings** → **Configuration**
4. Click **"Manage deployment token"**
5. **Copy** the token (it's a long string starting with deployment token characters)
6. Click **OK**

### Method B: Azure CLI
```powershell
# Login to Azure
az login

# Get the deployment token
az staticwebapp secrets list `
  --name togosolidaritenewweb `
  --resource-group <your-resource-group-name> `
  --query "properties.apiKey" `
  --output tsv
```

**Example Output:**
```
ey...very-long-token-string...xyz
```

---

## ✅ **Step 2: Add Deployment Token to Azure DevOps Pipeline**

### In Azure DevOps:

1. Go to your Azure DevOps project: 
   - https://dev.azure.com/AdjeteCloudSolution/TogoSolidarity

2. Navigate to **Pipelines** → Select your **"Publish Blazor WebAssembly"** pipeline

3. Click **Edit**

4. Click the **three dots (⋯)** in the top right → **Variables**

5. Click **+ Add** (or **New variable**)

6. Configure the variable:
   - **Name**: `AZURE_STATIC_WEB_APPS_API_TOKEN`
   - **Value**: Paste the deployment token from Step 1
   - ✅ **Keep this value secret** (check this box!)
   - **Let users override this value when running this pipeline**: Leave unchecked

7. Click **OK** → **Save**

---

## ✅ **Step 3: Verify Pipeline Configuration**

The pipeline has been updated with:
- ✅ Static Web App name: `togosolidaritenewweb`
- ✅ Correct artifact path for Blazor WebAssembly output
- ✅ Path filters to only trigger on Web/Core/Domain changes

### Pipeline Trigger Configuration:
```yaml
trigger:
  branches:
    include:
    - master
  paths:
    include:
    - 'TogoleseAssociationSystem.Domain/**'
    - 'TogoleseAssociationSystem.Core/**'
    - 'TogoleseSolidarity.Web/**'
```

**This means:** The pipeline will only run when you modify files in:
- `TogoleseAssociationSystem.Domain/`
- `TogoleseAssociationSystem.Core/`
- `TogoleseSolidarity.Web/`

---

## ✅ **Step 4: Test the Deployment**

### Option A: Trigger via Code Commit
```powershell
# Make a small change to trigger the pipeline
cd C:\Source\Repos\TogoSolidarity

# Add a comment or whitespace change to a file in the Web project
# For example, update a component

git add .
git commit -m "Trigger Blazor deployment to togosolidaritenewweb"
git push origin master
```

### Option B: Manual Pipeline Run
1. Go to **Pipelines** in Azure DevOps
2. Select **"Publish Blazor WebAssembly"** pipeline
3. Click **Run pipeline**
4. Select branch: **master**
5. Click **Run**

---

## ✅ **Step 5: Monitor Deployment**

### In Azure DevOps:
1. Go to **Pipelines** → **Recent runs**
2. Click on the running pipeline
3. Expand **Deploy to Azure Static Web Apps** step
4. Look for:
   ```
   ✅ Uploading app content to Azure Static Web Apps...
   ✅ App uploaded successfully
   ✅ Deployment complete
   ```

### In Azure Portal:
1. Go to your Static Web App: **togosolidaritenewweb**
2. Click **Environments** in the left menu
3. You should see:
   - **Production**: Active
   - **Status**: Ready
   - **Last deployed**: Recent timestamp

---

## 🔧 **Common Issues & Solutions**

### Issue 1: "No matching Static Web App was found"
**Cause:** Deployment token is invalid or Static Web App doesn't exist

**Fix:**
```powershell
# Verify Static Web App exists
az staticwebapp show `
  --name togosolidaritenewweb `
  --resource-group <resource-group-name>

# If it doesn't exist, create it:
az staticwebapp create `
  --name togosolidaritenewweb `
  --resource-group <resource-group-name> `
  --location centralindia `
  --sku Free
```

### Issue 2: "Artifact not found"
**Cause:** Build stage failed or artifact name mismatch

**Fix:**
1. Check the **Build** stage completed successfully
2. Verify artifact name is `web-drop` in both:
   - **PublishBuildArtifacts** task
   - **DownloadBuildArtifacts** task

### Issue 3: "401 Unauthorized" during deployment
**Cause:** Deployment token expired or incorrect

**Fix:**
1. Regenerate deployment token in Azure Portal
2. Update `AZURE_STATIC_WEB_APPS_API_TOKEN` variable in Azure DevOps
3. Re-run the pipeline

### Issue 4: App deploys but shows blank page
**Cause:** API base URL not configured or CORS issues

**Fix:**
1. Check `TogoleseSolidarity.Web/wwwroot/appsettings.json`:
   ```json
   {
     "ApiBaseUrl": "https://togosolidariteapi-f5cbhnd0azcdages.centralindia-01.azurewebsites.net"
   }
   ```

2. Verify API CORS allows your Static Web App URL:
   ```csharp
   // In API Program.cs
   builder.Services.AddCors(options =>
   {
       options.AddPolicy("AllowBlazorWasm", policy =>
       {
           policy.WithOrigins(
               "https://<your-static-web-app-url>.azurestaticapps.net"
           )
           .AllowAnyMethod()
           .AllowAnyHeader()
           .AllowCredentials();
       });
   });
   ```

---

## 📊 **Expected Deployment Flow**

```
1. Code Push to master (with changes in Web/Core/Domain)
   ↓
2. Pipeline Triggered: "Publish Blazor WebAssembly"
   ↓
3. Build Stage:
   - Install .NET 8 SDK
   - Restore NuGet packages
   - Build Domain → Core → Web projects
   - Run tests (optional, continueOnError: true)
   - Publish Blazor WebAssembly
   - Upload artifact "web-drop"
   ↓
4. Deploy Stage:
   - Download artifact "web-drop"
   - Deploy to Azure Static Web App: togosolidaritenewweb
   ↓
5. ✅ Deployment Complete
   - App available at: https://<generated-url>.azurestaticapps.net
```

---

## 🎯 **Next Steps After Successful Deployment**

1. **Get your Static Web App URL:**
   ```powershell
   az staticwebapp show `
     --name togosolidaritenewweb `
     --resource-group <resource-group-name> `
     --query "defaultHostname" `
     --output tsv
   ```

2. **Update API CORS** to allow the Static Web App URL

3. **Configure Custom Domain** (optional):
   - Azure Portal → Static Web App → Custom domains
   - Add your domain: e.g., `app.togosolidarity.com`

4. **Set up staging environments** (if needed):
   - Pull Request → Automatic preview deployment
   - Environment URL: `https://...-<pr-number>.<location>.azurestaticapps.net`

---

## 📝 **Quick Reference Commands**

```powershell
# Login to Azure
az login

# List all Static Web Apps
az staticwebapp list --output table

# Get deployment token
az staticwebapp secrets list `
  --name togosolidaritenewweb `
  --resource-group <rg-name> `
  --query "properties.apiKey" -o tsv

# Show Static Web App details
az staticwebapp show `
  --name togosolidaritenewweb `
  --resource-group <rg-name>

# Get Static Web App URL
az staticwebapp show `
  --name togosolidaritenewweb `
  --resource-group <rg-name> `
  --query "defaultHostname" -o tsv
```

---

## ✅ **Checklist**

- [ ] Got deployment token from Azure Portal
- [ ] Added `AZURE_STATIC_WEB_APPS_API_TOKEN` to Azure DevOps pipeline variables
- [ ] Marked the variable as **secret**
- [ ] Verified pipeline YAML references `togosolidaritenewweb`
- [ ] Committed and pushed changes
- [ ] Pipeline ran successfully
- [ ] App is accessible at Static Web App URL
- [ ] Updated API CORS with Static Web App URL
- [ ] Tested login/authentication flow

---

**Need Help?**
- Azure Static Web Apps Documentation: https://learn.microsoft.com/en-us/azure/static-web-apps/
- Azure DevOps Pipelines: https://learn.microsoft.com/en-us/azure/devops/pipelines/
