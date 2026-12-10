# ❌ Azure Deployment Failure - FIXED!

## 🐛 Error You Had
```
Error: Login failed with Error: Using auth-type: SERVICE_PRINCIPAL. 
Not all values are present. Ensure 'client-id' and 'tenant-id' are supplied.
```

## 🔍 Root Cause

The `azure/login@v1` action requires a service principal with:
- `client-id`
- `tenant-id`  
- `client-secret`
- `subscription-id`

Your `AZURE_CREDENTIALS` secret is either:
- ❌ Not configured
- ❌ Missing required fields
- ❌ In wrong format

## ✅ Solution: Use Publish Profile (Easier & Better!)

For App Service deployments, **publish profiles are simpler** than service principals:

### ✨ Advantages of Publish Profile:
- ✅ **Easier to get** - Just download from Azure Portal
- ✅ **No AAD permissions needed** - Works immediately
- ✅ **App-specific** - Only has access to one App Service
- ✅ **Auto-generated** - Azure creates it for you
- ✅ **More secure for single app** - Limited scope

### 🎯 How to Fix (3 Steps)

#### Step 1: Close Visual Studio
If deploy-api.yml is open in VS, close it first.

#### Step 2: Run the Fix Script
```powershell
.\fix-azure-deployment.ps1
```

This will:
- ✅ Update workflow to use publish profile
- ✅ Remove service principal login
- ✅ Create backup of original file

#### Step 3: Get Publish Profile

**Azure Portal Method:**
1. Go to: https://portal.azure.com
2. Navigate to App Services → `togolesesolidarityapi`
3. Click **"Get publish profile"** (top menu)
4. Open the downloaded `.PublishSettings` file in Notepad
5. Copy the ENTIRE XML content

**Azure CLI Method:**
```powershell
# Login
az login

# Get publish profile
az webapp deployment list-publishing-profiles `
  --name togolesesolidarityapi `
  --resource-group <your-resource-group> `
  --xml
```

#### Step 4: Add to GitHub Secrets

1. Go to: https://github.com/adjeteGuru/TogolesAssociationSystem/settings/secrets/actions
2. Click **"New repository secret"**
3. Name: `AZURE_API_PUBLISH_PROFILE`
4. Value: Paste the entire XML content
5. Click **"Add secret"**

#### Step 5: Commit and Push

```powershell
git add .github/workflows/deploy-api.yml
git commit -m "Fix: use publish profile instead of service principal"
git push origin AnotherTest
```

#### Step 6: Re-run Workflow

1. Go to: https://github.com/adjeteGuru/TogolesAssociationSystem/actions
2. Find the failed workflow run
3. Click **"Re-run all jobs"**
4. Watch it succeed! ✅

## 📊 Before vs After

### Before (Service Principal - Complex)
```yaml
- name: Login to Azure
  uses: azure/login@v1
  with:
    creds: ${{ secrets.AZURE_CREDENTIALS }}  # Needs complex JSON

- name: Deploy
  uses: azure/webapps-deploy@v3
  with:
    app-name: togolesesolidarityapi
    package: ./api-release

- name: Azure logout
  run: az logout
```

**Required Secret Format:**
```json
{
  "clientId": "...",
  "clientSecret": "...",
  "subscriptionId": "...",
  "tenantId": "..."
}
```

### After (Publish Profile - Simple)
```yaml
- name: Deploy
  uses: azure/webapps-deploy@v3
  with:
    app-name: togolesesolidarityapi
    publish-profile: ${{ secrets.AZURE_API_PUBLISH_PROFILE }}  # Simple XML
    package: ./api-release
```

**Required Secret:**
Just the XML from the `.PublishSettings` file!

## 🔐 Security Comparison

| Aspect | Service Principal | Publish Profile |
|--------|-------------------|-----------------|
| Scope | Subscription-wide | Single App Service |
| Setup complexity | High | Low |
| Permissions needed | AAD Admin | App Contributor |
| Rotation | Manual | Auto with reset |
| Best for | Multi-resource | Single App Service |

For deploying a single App Service, **publish profile is more secure** because it has limited scope!

## 🆘 Troubleshooting

### If fix script doesn't work:
**Manual Fix:**
1. Open `.github\workflows\deploy-api.yml`
2. Find the `deploy-api` job
3. Delete these steps:
   ```yaml
   - name: Login to Azure
   - name: Azure logout
   ```
4. In `Deploy to Azure App Service`, change:
   ```yaml
   # FROM:
   creds: ${{ secrets.AZURE_CREDENTIALS }}
   slot-name: ...
   
   # TO:
   publish-profile: ${{ secrets.AZURE_API_PUBLISH_PROFILE }}
   ```

### If you can't get publish profile:
You might not have permission. Contact your Azure administrator.

### If deployment still fails after adding secret:
1. Verify secret name is exact: `AZURE_API_PUBLISH_PROFILE`
2. Verify you pasted the ENTIRE XML (starts with `<publishData>`)
3. Check the App Service name matches: `togolesesolidarityapi`

## ✅ Success Criteria

You'll know it's working when:
- [ ] No "Login to Azure" step in workflow
- [ ] Uses `publish-profile` parameter
- [ ] Workflow runs without authentication errors
- [ ] API deploys successfully to Azure
- [ ] CORS fix is deployed
- [ ] Blazor app can call API

## 📚 Additional Resources

- **Get Publish Profile Guide:** `.github\GET_PUBLISH_PROFILE.md`
- **Azure Web Apps Deploy Action:** https://github.com/Azure/webapps-deploy
- **Azure Portal:** https://portal.azure.com

## 🎉 Final Steps

After deployment succeeds:
1. ✅ Test CORS fix - visit Blazor app
2. ✅ Try to login
3. ✅ Verify no CORS errors in browser console
4. ✅ Celebrate! 🎊

---

**This is the recommended approach for App Service deployment!** 🚀
