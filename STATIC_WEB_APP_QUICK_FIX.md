# 🚀 Quick Fix: Deploy Blazor to Azure Static Web App (togosolidaritenewweb)

## What Was Fixed:
✅ Updated pipeline to reference correct Static Web App: **togosolidaritenewweb**
✅ Fixed artifact paths for Blazor WebAssembly deployment
✅ Added proper path filters to prevent unnecessary pipeline runs

---

## ⚡ Quick Start (3 Steps)

### **Step 1: Run the Setup Script**
```powershell
cd C:\Source\Repos\TogoSolidarity
.\setup-static-web-app-deployment.ps1
```

This script will:
- Check if Static Web App exists
- Retrieve the deployment token
- Copy it to your clipboard
- Show you exactly what to do next

### **Step 2: Add Token to Azure DevOps**

1. Go to: https://dev.azure.com/AdjeteCloudSolution/TogoSolidarity/_build
2. Click: **Pipelines** → **"Publish Blazor WebAssembly"**
3. Click: **Edit** → **Variables** (three dots ⋯)
4. Click: **+ Add** or **New variable**
5. Enter:
   - **Name**: `AZURE_STATIC_WEB_APPS_API_TOKEN`
   - **Value**: (paste token from Step 1)
   - ✅ **Keep this value secret**: CHECKED
6. Click: **OK** → **Save**

### **Step 3: Deploy**

```powershell
# Option A: Commit changes to trigger deployment
git add .
git commit -m "Fix: Deploy to togosolidaritenewweb"
git push origin master

# Option B: Run pipeline manually in Azure DevOps
# Go to Pipelines → "Publish Blazor WebAssembly" → Run pipeline
```

---

## 📋 Manual Token Retrieval (If Script Doesn't Work)

### Azure Portal Method:
1. Go to: https://portal.azure.com
2. Search: **togosolidaritenewweb**
3. Click: **Settings** → **Configuration**
4. Click: **Manage deployment token**
5. **Copy** the token
6. Click: **OK**

### Azure CLI Method:
```powershell
az login

az staticwebapp secrets list `
  --name togosolidaritenewweb `
  --resource-group <your-resource-group> `
  --query "properties.apiKey" `
  --output tsv
```

---

## 🔍 Verify Deployment

After pipeline runs:

1. **Check Azure DevOps**: Pipelines → View run → Verify "Deploy to Azure Static Web Apps" is green ✅

2. **Check Azure Portal**:
   - Go to: **togosolidaritenewweb**
   - Click: **Environments**
   - Verify: **Production** shows "Ready"

3. **Get your app URL**:
```powershell
az staticwebapp show `
  --name togosolidaritenewweb `
  --resource-group <rg-name> `
  --query "defaultHostname" `
  --output tsv
```

4. **Open in browser**: https://<returned-url>

---

## ⚠️ Common Issues

### Issue: "No matching Static Web App found"
**Fix**: Token is wrong or Static Web App doesn't exist
- Re-run: `.\setup-static-web-app-deployment.ps1`
- Verify Static Web App exists in Azure Portal

### Issue: Pipeline doesn't trigger
**Fix**: Path filters - only triggers on changes to:
- `TogoleseAssociationSystem.Domain/**`
- `TogoleseAssociationSystem.Core/**`
- `TogoleseSolidarity.Web/**`

**Solution**: Modify a file in one of these folders or run manually

### Issue: App loads but shows blank page
**Fix**: API URL configuration
1. Check: `TogoleseSolidarity.Web/wwwroot/appsettings.json`
2. Verify `ApiBaseUrl` points to: `https://togosolidariteapi-f5cbhnd0azcdages.centralindia-01.azurewebsites.net`
3. Update API CORS to allow Static Web App URL

---

## 📚 Full Documentation

For detailed troubleshooting and advanced configuration:
- See: `.github/STATIC_WEB_APP_DEPLOYMENT_FIX.md`

---

## ✅ Checklist

- [ ] Run `setup-static-web-app-deployment.ps1`
- [ ] Copy deployment token
- [ ] Add `AZURE_STATIC_WEB_APPS_API_TOKEN` to Azure DevOps (as secret)
- [ ] Commit and push changes
- [ ] Verify pipeline runs successfully
- [ ] Test app at Static Web App URL
- [ ] Update API CORS with Static Web App URL

---

**Questions?** Check the full guide: `.github/STATIC_WEB_APP_DEPLOYMENT_FIX.md`
