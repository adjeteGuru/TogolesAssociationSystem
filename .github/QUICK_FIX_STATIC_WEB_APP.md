# 🚨 QUICK FIX: Azure Static Web Apps Deployment Error

## Error You're Seeing
```
The content server has rejected the request with: BadRequest
Reason: No matching Static Web App was found or the api key was invalid.
```

## ⚡ Quick Fix (5 Minutes)

### Option 1: Run PowerShell Script (Easiest)
```powershell
# Run this in PowerShell from your project root
.\setup-azure-static-web-app.ps1
```

This script will:
✅ Check if you have a Static Web App
✅ Create one if needed
✅ Get the deployment token
✅ Copy it to your clipboard
✅ Show you exactly what to do next

### Option 2: Manual Fix (Azure Portal)

#### Step 1: Get Deployment Token from Azure
1. Go to [Azure Portal](https://portal.azure.com)
2. Search for "Static Web Apps" (or go to **All Resources**)
3. Click on your Static Web App (or create one if it doesn't exist)
4. Go to **Settings** → **Configuration**
5. Click **Manage deployment token**
6. **Copy the token**

#### Step 2: Update GitHub Secret
1. Go to: https://github.com/adjeteGuru/TogolesAssociationSystem/settings/secrets/actions
2. Find `AZURE_STATIC_WEB_APPS_API_TOKEN`
3. Click **Update** (or **New repository secret** if missing)
4. Paste the token from Step 1
5. Click **Update secret**

#### Step 3: Re-run Workflow
1. Go to: https://github.com/adjeteGuru/TogolesAssociationSystem/actions
2. Find the failed workflow run
3. Click **Re-run all jobs**

## 🆕 If Static Web App Doesn't Exist

### Create via Azure Portal
1. Go to: https://portal.azure.com/#create/Microsoft.StaticApp
2. Configure:
   - **Name**: `togolesesolidarity`
   - **Region**: Same as your API (Central India)
   - **SKU**: Free
   - **Deployment source**: GitHub
   - **Repository**: `adjeteGuru/TogolesAssociationSystem`
   - **Branch**: `main` or `OptimizePipelines`
   - **Build Presets**: Blazor
   - **App location**: `/TogoleseSolidarity.Web`
   - **Output location**: `wwwroot`
3. Click **Create**
4. Wait for deployment to complete
5. Get deployment token (see Step 1 above)

### Create via Azure CLI
```powershell
az login

az staticwebapp create \
  --name togolesesolidarity \
  --resource-group <your-resource-group> \
  --location centralindia \
  --sku Free
```

## ✅ Verify It's Fixed

After updating the secret:
1. Workflow should succeed
2. You'll see: "Deployment successful!"
3. Your app will be live at: `https://<your-app>.azurestaticapps.net`

## 🔧 Additional Configuration Needed

### Update API CORS (Important!)
After successful deployment, add your Static Web App URL to API CORS:

**File**: `TogolesAssociationSystem.API\Program.cs`

```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowSpecificOrigins", policy =>
    {
        policy.WithOrigins(
                "https://localhost:7214",
                "https://togolesesolidarity.azurestaticapps.net"  // Add this!
              )
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()
              .WithExposedHeaders("X-Total-Count");
    });
});
```

## 📚 More Information

- Detailed guide: `.github/AZURE_STATIC_WEB_APPS_TROUBLESHOOTING.md`
- PowerShell script: `setup-azure-static-web-app.ps1`
- Azure docs: https://docs.microsoft.com/en-us/azure/static-web-apps/

## 🆘 Still Having Issues?

Check these common problems:

1. **Token is truncated**: Make sure you copied the entire token
2. **Wrong app**: Verify the Static Web App name matches
3. **Token expired**: Regenerate the token in Azure Portal
4. **App doesn't exist**: Create it using the steps above

---

**Need help?** Open an issue or check the troubleshooting guide!
