# GitHub Secrets vs Azure App Service Configuration

## 🔍 The Confusion

You added secrets to GitHub, but your app still can't access them at runtime. Here's why:

```
┌─────────────────────────┐        ┌──────────────────────────┐
│   GitHub Secrets        │        │  Azure App Service       │
│                         │        │  Configuration           │
├─────────────────────────┤        ├──────────────────────────┤
│ ✅ Available in:        │        │ ✅ Available to:         │
│   - Workflow YAML       │        │   - Running application  │
│   - During build        │        │   - At runtime           │
│   - During deploy       │        │   - Via Configuration    │
│                         │        │                          │
│ ❌ NOT available to:    │        │ ❌ NOT available in:     │
│   - Running application │        │   - GitHub workflows     │
│   - At runtime          │        │   - Build process        │
└─────────────────────────┘        └──────────────────────────┘
```

## 🎯 What You Have

### GitHub Secrets (Workflow-time only)
```
AZUREAD_AUDIENCE              → For use in workflow
AZUREAD_ISSUER                → For use in workflow
CONNECTIONSTRINGS_WEBCONNECTIONSTRING → For use in workflow
STRIPE_PUBLISHABLEKEY         → For use in workflow
STRIPE_SECRETKEY              → For use in workflow
STRIPE_WEBHOOKSECRET          → For use in workflow
```

**Accessible via:** `${{ secrets.NAME }}` in YAML files only

## 🚨 Why Your App Fails

Your `Program.cs` tries to read these at runtime:

```csharp
// Line 197 - Looking for this in Azure App Service Configuration
string signingKey = builder.Configuration["signingkey-secret"]
    ?? throw new InvalidOperationException("Not found");  // ❌ THROWS!

// Your app tries to read from Configuration (Azure), not GitHub
var connString = builder.Configuration.GetConnectionString("WebConnectionString");  // ❌ NULL!
```

**The lookup process when app runs:**
1. Check Azure App Service Configuration → ❌ Not there
2. Check appsettings.json → ❌ Not there (you removed passwords)
3. **Result:** `null` → Exception → 500.30 error

## ✅ The Solution: Bridge the Gap

You need to **transfer GitHub Secrets to Azure Configuration**. Three ways to do this:

### Option 1: Automated via Workflow ⭐ (Recommended)

The workflow I just updated does this automatically:

```yaml
- name: Configure App Service Settings
  run: |
    az webapp config appsettings set \
      --settings \
        AzureAd__Audience="${{ secrets.AZUREAD_AUDIENCE }}" \
        signingkey-secret="${{ secrets.JWT_SIGNING_KEY }}"
```

**How it works:**
1. Workflow runs → Reads GitHub Secrets
2. Uses Azure CLI → Configures Azure App Service
3. Your app runs → Reads from Azure Configuration ✅

**Steps:**
1. Add missing secret: `JWT_SIGNING_KEY` to GitHub
2. Commit the updated workflow
3. Push to trigger deployment
4. Settings are automatically configured!

### Option 2: Manual via Script

```powershell
.\configure-from-github-secrets.ps1
```

This script:
1. Asks you for the values from your GitHub Secrets
2. Configures Azure App Service with those values
3. Restarts the app

### Option 3: Manual via Azure Portal

1. Open: https://portal.azure.com
2. Go to: App Services → togolesesolidarityapi → Configuration
3. Add each setting manually
4. Save and restart

## 📊 Comparison

| Method | Effort | Automatic | Best For |
|--------|--------|-----------|----------|
| **Option 1: Workflow** | Low (one-time setup) | ✅ Yes | Production, CI/CD |
| **Option 2: Script** | Medium (manual entry) | Partial | Quick fix |
| **Option 3: Portal** | High (many clicks) | ❌ No | One-time setup |

## 🔐 Security Best Practices

### ✅ Good: Current Setup
```
Secrets in GitHub → Used by workflow → Configured in Azure
                      (automated)            (secure)
```

### ❌ Bad: What Not to Do
```
Secrets in appsettings.json → Committed to Git → Everyone can see
            (insecure!)            (bad!)          (very bad!)
```

## 🚀 Quick Action Plan

### Step 1: Generate JWT Signing Key

```powershell
$bytes = New-Object byte[] 32
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$key = [Convert]::ToBase64String($bytes)
Write-Host $key
```

### Step 2: Add to GitHub Secrets

1. Go to: https://github.com/adjeteGuru/TogolesAssociationSystem/settings/secrets/actions
2. Click "New repository secret"
3. Name: `JWT_SIGNING_KEY`
4. Value: (paste the generated key)
5. Save

### Step 3: Deploy

```powershell
# Commit the updated workflow
git add .github/workflows/deploy-api.yml
git commit -m "Add automated Azure configuration from GitHub Secrets"
git push origin master
```

### Step 4: Watch It Work

1. Go to: https://github.com/adjeteGuru/TogolesAssociationSystem/actions
2. Watch the workflow run
3. See "Configure App Service Settings" step
4. Settings are now in Azure!
5. Your app will start successfully! ✅

## 📋 Required GitHub Secrets

Make sure you have all of these:

- [ ] `AZUREAD_AUDIENCE` ✅ (you have this)
- [ ] `AZUREAD_ISSUER` ✅ (you have this)
- [ ] `CONNECTIONSTRINGS_WEBCONNECTIONSTRING` ✅ (you have this)
- [ ] `STRIPE_PUBLISHABLEKEY` ✅ (you have this)
- [ ] `STRIPE_SECRETKEY` ✅ (you have this)
- [ ] `STRIPE_WEBHOOKSECRET` ✅ (you have this)
- [ ] `JWT_SIGNING_KEY` ❌ **ADD THIS!**
- [ ] `AZURE_API_PUBLISH_PROFILE` ✅ (for deployment)

## 🎯 Expected Results

**Before (500.30 error):**
```
App starts → Looks for signingkey-secret → Not in Azure → Crash
```

**After:**
```
Workflow runs → Configures Azure → App starts → Reads from Azure → Works! ✅
```

## 🆘 Troubleshooting

### If workflow step fails:
- Make sure you have `AZURE_CREDENTIALS` secret set
- OR the workflow uses publish-profile (already configured)

### If app still crashes:
- Check Azure Portal → App Service → Configuration
- Verify all settings are present
- Check values are not empty

### To verify settings in Azure:
```powershell
az webapp config appsettings list --name togolesesolidarityapi --resource-group togosolidarity-rg
```

## ✅ Success Checklist

After deploying:

- [ ] Workflow completes successfully
- [ ] "Configure App Service Settings" step succeeds
- [ ] App Service restarts
- [ ] Go to API URL - should work (no 500.30)
- [ ] Try to login from Blazor app - should work
- [ ] No CORS errors (already fixed)

---

**Ready?** Add `JWT_SIGNING_KEY` to GitHub Secrets, then push! 🚀
