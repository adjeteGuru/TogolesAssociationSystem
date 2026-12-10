# ✅ Deployment Checklist - togosolidaritenewweb

## Static Web App Created Successfully! 🎉

**Static Web App Details:**
- **Name**: togosolidaritenewweb
- **URL**: https://agreeable-pond-0722d0d00.6.azurestaticapps.net
- **Resource Group**: TogoSolidarity-RG
- **Location**: East Asia
- **SKU**: Free ($0/month)

**Deployment Token** (already copied to clipboard):
```
5c5c1bd6468b366353ca8327f1b2f1ad84ee9eb6e72bc6e4749ab77ec5cc010606-ee593450-a2ed-4986-8ba6-64e7c946870300014210722d0d00
```

---

## 📋 **Complete These Steps:**

### ✅ **Step 1: Add Deployment Token to Azure DevOps**

1. Go to: https://dev.azure.com/AdjeteCloudSolution/TogoSolidarity/_build

2. Click: **Pipelines** → **"Blazor WebAssembly - Static Web App"** (or similar name)

3. Click: **Edit** → **Variables** (three dots ⋯)

4. **Check if variable exists:**
   - If `AZURE_STATIC_WEB_APPS_API_TOKEN` **exists** → Click **Update**
   - If it **doesn't exist** → Click **+ Add**

5. **Configure variable:**
   ```
   Name:  AZURE_STATIC_WEB_APPS_API_TOKEN
   Value: 5c5c1bd6468b366353ca8327f1b2f1ad84ee9eb6e72bc6e4749ab77ec5cc010606-ee593450-a2ed-4986-8ba6-64e7c946870300014210722d0d00
   [X] Keep this value secret: CHECKED
   ```

6. Click: **OK** → **Save**

**Status:** [ ] Complete

---

### ✅ **Step 2: Update API CORS Configuration**

**Already done!** ✅ The API `Program.cs` has been updated to include:
```csharp
"https://agreeable-pond-0722d0d00.6.azurestaticapps.net"
```

You need to **deploy the API** for this change to take effect.

**Status:** [ ] Complete (after API deployment)

---

### ✅ **Step 3: Commit and Push All Changes**

Commit the changes made:
- ✅ Auth service fixes (refresh token bug)
- ✅ Pipeline configuration (togosolidaritenewweb)
- ✅ API CORS update (new Static Web App URL)

```powershell
cd C:\Source\Repos\TogoSolidarity

# Review changes
git status

# Stage all changes
git add .

# Commit with descriptive message
git commit -m "Deploy: Add togosolidaritenewweb Static Web App + Auth fixes

- Created new Static Web App: togosolidaritenewweb
- Updated azure-pipelines-web.yml to deploy to new app
- Fixed refresh token race condition in TokenStore
- Updated API CORS to allow new Static Web App URL
- Added deployment automation scripts"

# Push to Azure DevOps
git push origin master
```

**Status:** [ ] Complete

---

### ✅ **Step 4: Deploy API (for CORS update)**

The API needs to be redeployed so it accepts requests from your new Static Web App.

**Option A: Trigger API Pipeline Manually**
1. Go to: Azure DevOps → Pipelines → **"Deploy API to Azure Web App"**
2. Click: **Run pipeline** → Select **master** → **Run**

**Option B: Automatic (if pipeline is triggered by commits)**
- The API pipeline may auto-trigger when you push changes

**Status:** [ ] Complete

---

### ✅ **Step 5: Monitor Blazor WebAssembly Deployment**

After pushing to master, the pipeline should automatically run.

**Monitor the Pipeline:**
1. Go to: https://dev.azure.com/AdjeteCloudSolution/TogoSolidarity/_build

2. Click: **Pipelines** → **Recent runs**

3. Find: **"Publish Blazor WebAssembly"** pipeline run

4. Watch the stages:
   - **Build Stage**: Should complete successfully ✅
   - **Deploy Stage**: Watch for "Deploy to Azure Static Web Apps" step

**Expected Output:**
```
Uploading app content to Azure Static Web Apps...
✅ App uploaded successfully
✅ Deployment complete
```

**Status:** [ ] Complete

---

### ✅ **Step 6: Verify Deployment in Azure Portal**

1. Go to: https://portal.azure.com

2. Search: **togosolidaritenewweb**

3. Click: **Environments** (left menu)

4. Verify:
   - **Production** environment: **Ready** status
   - **Last deployed**: Recent timestamp

**Status:** [ ] Complete

---

### ✅ **Step 7: Test the Live Application**

1. **Open the app:**
   - URL: https://agreeable-pond-0722d0d00.6.azurestaticapps.net

2. **Test basic functionality:**
   - [ ] App loads (no blank page)
   - [ ] Navigation works
   - [ ] API calls work (check browser console for CORS errors)

3. **Test authentication flow:**
   - [ ] Register new user
   - [ ] Login with credentials
   - [ ] Verify no refresh token 401 errors (check browser Network tab)
   - [ ] Authenticated API calls work
   - [ ] Refresh token rotation works correctly

4. **Check browser console:**
   - [ ] No JavaScript errors
   - [ ] No CORS errors
   - [ ] No 401 Unauthorized errors on refresh

**Status:** [ ] Complete

---

## 🔍 **Troubleshooting**

### Issue: Pipeline doesn't trigger automatically
**Cause:** Path filters - only triggers on changes to:
- `TogoleseAssociationSystem.Domain/**`
- `TogoleseAssociationSystem.Core/**`
- `TogoleseSolidarity.Web/**`

**Fix:** Run pipeline manually or modify a file in one of these folders.

---

### Issue: Deployment fails with "No matching Static Web App"
**Cause:** Token not set correctly in pipeline variables.

**Fix:**
1. Verify variable name is exactly: `AZURE_STATIC_WEB_APPS_API_TOKEN`
2. Verify it's marked as **secret**
3. Try regenerating the token and updating the variable

**Get new token:**
```powershell
az staticwebapp secrets list `
  --name togosolidaritenewweb `
  --resource-group TogoSolidarity-RG `
  --query "properties.apiKey" `
  --output tsv
```

---

### Issue: App loads but shows CORS errors
**Cause:** API hasn't been redeployed with updated CORS configuration.

**Fix:** Deploy the API (Step 4 above).

**Verify CORS in API logs:**
1. Go to: Azure Portal → API App Service → Log stream
2. Look for: `CORS policy executed` messages
3. Check: `Access-Control-Allow-Origin` header includes your Static Web App URL

---

### Issue: Refresh token still fails (401 errors)
**Cause:** Auth fixes not deployed to API yet.

**Fix:** 
1. Ensure API is redeployed with the TokenStore fixes
2. Clear browser cache and local storage
3. Re-login to get new refresh token

---

## 📊 **Summary**

**What's Been Done:**
- ✅ Created Static Web App: togosolidaritenewweb
- ✅ Updated pipeline configuration
- ✅ Fixed refresh token race condition
- ✅ Updated API CORS configuration

**What You Need to Do:**
1. [ ] Add deployment token to Azure DevOps pipeline
2. [ ] Commit and push changes
3. [ ] Deploy API (for CORS update)
4. [ ] Monitor Blazor WebAssembly deployment
5. [ ] Test the live application

**URLs:**
- **Blazor App**: https://agreeable-pond-0722d0d00.6.azurestaticapps.net
- **API**: https://togosolidariteapi-f5cbhnd0azcdages.centralindia-01.azurewebsites.net
- **Azure DevOps**: https://dev.azure.com/AdjeteCloudSolution/TogoSolidarity/_build

---

## 🎯 **Next Actions (Priority Order)**

1. **Immediate**: Add token to Azure DevOps pipeline variables
2. **Immediate**: Commit and push all changes
3. **Wait for**: Blazor pipeline to complete
4. **Then**: Deploy API for CORS update
5. **Then**: Test the live application
6. **Optional**: Set up custom domain (if needed)

---

**Need Help?**
- Check: `.github/STATIC_WEB_APP_DEPLOYMENT_FIX.md` (detailed guide)
- Check: `.github/STATIC_WEB_APP_CONFIGURATION.md` (configuration reference)
- Azure Static Web Apps Docs: https://learn.microsoft.com/en-us/azure/static-web-apps/
