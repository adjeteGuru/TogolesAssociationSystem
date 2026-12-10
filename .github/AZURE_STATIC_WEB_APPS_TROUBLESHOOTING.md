# Azure Static Web Apps - Setup and Troubleshooting Guide

## Issue: "No matching Static Web App was found or the api key was invalid"

This error occurs when the deployment token is invalid or the Static Web App resource doesn't exist.

## 🔍 Step 1: Check if Static Web App Exists

### Option A: Azure Portal
1. Go to [Azure Portal](https://portal.azure.com)
2. Search for "Static Web Apps" in the top search bar
3. Check if you have a Static Web App resource

### Option B: Azure CLI
```powershell
# Login to Azure
az login

# List all Static Web Apps in your subscription
az staticwebapp list --query "[].{Name:name, ResourceGroup:resourceGroup, Location:location}" --output table

# If you have a specific resource group
az staticwebapp list --resource-group <your-resource-group-name> --output table
```

## 🆕 Step 2: Create Static Web App (If Doesn't Exist)

### Option A: Azure Portal
1. Go to [Azure Portal](https://portal.azure.com)
2. Click **+ Create a resource**
3. Search for "Static Web App" and select it
4. Click **Create**
5. Configure:
   - **Subscription**: Your Azure subscription
   - **Resource Group**: Same as your API (or create new)
   - **Name**: `togolesesolidarity` (or your preferred name)
   - **Plan type**: Free (or Standard if needed)
   - **Region**: Same as your API (`Central India` or closest)
   - **Deployment details**:
     - Source: **GitHub**
     - Organization: `adjeteGuru`
     - Repository: `TogolesAssociationSystem`
     - Branch: `main`
   - **Build Details**:
     - Build Presets: **Blazor**
     - App location: `/TogoleseSolidarity.Web`
     - Api location: (leave empty - you have separate API)
     - Output location: `wwwroot`
6. Click **Review + create** → **Create**

### Option B: Azure CLI
```powershell
# Create Static Web App
az staticwebapp create \
  --name togolesesolidarity \
  --resource-group <your-resource-group> \
  --location centralindia \
  --source https://github.com/adjeteGuru/TogolesAssociationSystem \
  --branch main \
  --app-location "/TogoleseSolidarity.Web" \
  --output-location "wwwroot" \
  --login-with-github
```

## 🔑 Step 3: Get the Deployment Token

### Option A: Azure Portal
1. Go to your Static Web App resource
2. In the left menu, click **Settings** → **Configuration**
3. Click **Manage deployment token**
4. Copy the deployment token
5. Click **OK**

### Option B: Azure CLI
```powershell
# Get deployment token
az staticwebapp secrets list \
  --name togolesesolidarity \
  --resource-group <your-resource-group> \
  --query "properties.apiKey" \
  --output tsv
```

## 🔐 Step 4: Update GitHub Secret

1. Go to your GitHub repository: `https://github.com/adjeteGuru/TogolesAssociationSystem`
2. Click **Settings** → **Secrets and variables** → **Actions**
3. Find `AZURE_STATIC_WEB_APPS_API_TOKEN`
4. Click **Update** (or **New repository secret** if it doesn't exist)
5. Paste the deployment token from Step 3
6. Click **Add secret** or **Update secret**

## ✅ Step 5: Test the Deployment

### Option A: Manual Workflow Dispatch
1. Go to **Actions** tab
2. Click **Deploy Blazor WASM to Azure** in the left sidebar
3. Click **Run workflow** → Select `OptimizePipelines` branch → **Run workflow**
4. Monitor the workflow execution

### Option B: Push to Trigger
```powershell
# Make a small change and push
git checkout OptimizePipelines
git add .
git commit -m "Test Static Web Apps deployment"
git push origin OptimizePipelines
```

## 🐛 Troubleshooting

### Issue: Still getting "No matching Static Web App" error

**Solution 1: Verify Token**
```powershell
# The token should start with something like:
# "45c4e..."
# And be quite long (64+ characters)

# Verify the token in GitHub secret is not truncated
```

**Solution 2: Check Resource Name**
- Ensure the Static Web App name in Azure matches what you expect
- The deployment token is tied to a specific Static Web App resource

**Solution 3: Regenerate Token**
1. In Azure Portal, go to Static Web App
2. **Settings** → **Configuration** → **Manage deployment token**
3. Click **Reset token**
4. Copy the new token
5. Update GitHub secret

### Issue: "Oryx" or build errors

**Solution: Skip Build (Recommended)**
Your workflow already builds the app, so tell Static Web Apps to skip building:
```yaml
- name: Deploy to Azure Static Web Apps
  uses: Azure/static-web-apps-deploy@v1
  with:
    azure_static_web_apps_api_token: ${{ secrets.AZURE_STATIC_WEB_APPS_API_TOKEN }}
    repo_token: ${{ secrets.GITHUB_TOKEN }}
    action: "upload"
    app_location: "./blazor-release"
    skip_app_build: true      # ✅ Already included
    skip_api_build: true      # ✅ Already included
```

### Issue: App deploys but doesn't work

**Solution 1: Check API URL**
Your Blazor app is configured to call:
```
https://togolesesolidarityapi-dxanh3ckcwfxfeds.centralindia-01.azurewebsites.net
```

Ensure this URL is correct and the API is running.

**Solution 2: Configure CORS**
Add your Static Web App URL to the API's CORS policy in `Program.cs`:
```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowSpecificOrigins", policy =>
    {
        policy.WithOrigins(
                "https://localhost:7214",
                "https://togolesesolidarity.azurestaticapps.net",  // Add this
                "https://<your-custom-domain>"                      // If you have one
              )
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()
              .WithExposedHeaders("X-Total-Count");
    });
});
```

## 📋 Quick Command Reference

```powershell
# Check if Static Web App exists
az staticwebapp list --output table

# Get deployment token
az staticwebapp secrets list --name togolesesolidarity --resource-group <rg-name>

# Show Static Web App details
az staticwebapp show --name togolesesolidarity --resource-group <rg-name>

# Get hostname
az staticwebapp show --name togolesesolidarity --resource-group <rg-name> --query "defaultHostname" --output tsv
```

## 🎯 Expected Result

After fixing the deployment token:
1. Workflow runs successfully
2. Static Web App URL becomes active
3. Blazor WASM app loads in browser
4. API calls work (if CORS is configured)

## 📝 Next Steps After Successful Deployment

1. ✅ Get the Static Web App URL from Azure Portal
2. ✅ Update workflow file with correct URL (line 60 in `deploy-blazor.yml`)
3. ✅ Configure custom domain (optional)
4. ✅ Add Static Web App URL to API CORS policy
5. ✅ Test authentication flow end-to-end

---

**Need Help?**
- Azure Static Web Apps Docs: https://docs.microsoft.com/en-us/azure/static-web-apps/
- GitHub Actions Docs: https://docs.github.com/en/actions
- Raise issue: https://github.com/Azure/static-web-apps/issues
