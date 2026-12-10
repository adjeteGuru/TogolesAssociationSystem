# 🎯 appsettings.Production.json Configuration Guide

## ✅ You're Using the Right Approach!

By creating `appsettings.Production.json`, you're using **environment-specific configuration files** - a best practice for .NET applications!

## 📊 Configuration Hierarchy

ASP.NET Core loads configuration in this order (later sources override earlier):

```
1. appsettings.json (base settings)
   ↓
2. appsettings.{Environment}.json (environment-specific)
   ↓
3. Azure App Service Configuration (environment variables)
   ↓ (highest priority)
4. Azure Key Vault (if configured)
```

## 🔄 How It Works

### When Deployed to Azure (Production):

```
1. ASPNETCORE_ENVIRONMENT = Production
   ↓
2. Loads: appsettings.json
   ↓
3. Loads: appsettings.Production.json ✅ (your file!)
   ↓
4. Merges with App Service Configuration (if any)
   ↓
5. App uses merged configuration
```

## 📁 Your Current Setup

### appsettings.json (Base)
```json
{
  "AllowedHosts": "*",
  "Logging": {
    "LogLevel": {
      "Default": "Information"
    }
  }
  // No secrets here - committed to Git ✅
}
```

### appsettings.Development.json (Local Dev)
```json
{
  "signingkey-secret": "local-dev-key",
  "ConnectionStrings": {
    "DefaultConnectionString": "Server=(localdb)..."
  }
  // Local secrets - NOT committed (in .gitignore) ✅
}
```

### appsettings.Production.json (Azure)
```json
{
  "signingkey-secret": "production-key",
  "ConnectionStrings": {
    "WebConnectionString": "Server=tcp:azure..."
  },
  "Stripe": {
    "SecretKey": "sk_test_..."
  }
  // Production secrets - MUST NOT be committed! ⚠️
}
```

## ✅ Setup Steps

### Step 1: Configure appsettings.Production.json

Run the script:
```powershell
.\configure-production-appsettings.ps1
```

This will:
- ✅ Generate JWT signing key
- ✅ Add database connection string
- ✅ Add Stripe settings
- ✅ Check .gitignore

### Step 2: Verify .gitignore

Your `.gitignore` **MUST** include:
```gitignore
# Don't commit production secrets!
**/appsettings.Production.json

# But DO commit the template
# (empty values for reference)
```

**Option 1: Commit empty template** (Recommended)
```json
{
  "signingkey-secret": "",  // ← Empty!
  "ConnectionStrings": {
    "WebConnectionString": ""  // ← Empty!
  }
}
```
Commit this so team knows the structure.

**Option 2: Don't commit at all**
Add `appsettings.Production.json` to `.gitignore` completely.

### Step 3: Deploy

**IMPORTANT:** The configured file needs to be deployed to Azure!

**Two ways to deploy:**

#### A. Via Git (If not in .gitignore)
```powershell
git add TogolesAssociationSystem.API/appsettings.Production.json
git commit -m "Configure production settings"
git push origin master
```

GitHub Actions will deploy it ✅

#### B. Via Workflow Environment Variables (Recommended)

Create GitHub Secrets and inject during build:

1. Add secrets to GitHub:
   - `JWT_SIGNING_KEY`
   - `AZURE_SQL_CONNECTION_STRING`
   - `STRIPE_SECRET_KEY`
   - etc.

2. Update workflow to create file:
```yaml
- name: Create appsettings.Production.json
  run: |
    cat > ./TogolesAssociationSystem.API/appsettings.Production.json << EOF
    {
      "signingkey-secret": "${{ secrets.JWT_SIGNING_KEY }}",
      "ConnectionStrings": {
        "WebConnectionString": "${{ secrets.AZURE_SQL_CONNECTION_STRING }}"
      },
      "Stripe": {
        "SecretKey": "${{ secrets.STRIPE_SECRET_KEY }}"
      }
    }
    EOF
```

This way secrets never go to Git! ✅

## 🔒 Security Best Practices

### ✅ DO:
- Keep `appsettings.Production.json` out of Git (if has secrets)
- Use GitHub Secrets to inject values during deployment
- Use different secrets for dev/staging/production
- Rotate secrets regularly

### ❌ DON'T:
- Commit real secrets to Git
- Use production secrets in development
- Share secrets via email/chat
- Hard-code secrets in code

## 📊 Comparison: Methods

| Method | Pros | Cons |
|--------|------|------|
| **appsettings.Production.json** (Your choice) | ✅ Standard .NET approach<br>✅ Version control friendly<br>✅ Easy to manage | ⚠️ Must secure the file<br>⚠️ Need deployment strategy |
| **Azure App Service Config** | ✅ Secrets not in files<br>✅ Easy to update | ⚠️ Not in source control<br>⚠️ Can forget what's configured |
| **Azure Key Vault** | ✅ Most secure<br>✅ Audit logging | ⚠️ More complex<br>⚠️ Additional cost |
| **Environment Variables** | ✅ Simple<br>✅ Standard approach | ⚠️ Hard to track<br>⚠️ Can be forgotten |

## 🎯 Recommended: Hybrid Approach

**Best practice for your setup:**

1. **appsettings.json** - Public settings (committed)
2. **appsettings.Production.json** - Structure only (empty values)
3. **GitHub Secrets** - Actual secret values
4. **Workflow** - Injects secrets during build

## 🚀 Quick Commands

```powershell
# Configure production file
.\configure-production-appsettings.ps1

# Check what's configured
Get-Content TogolesAssociationSystem.API\appsettings.Production.json | ConvertFrom-Json

# Verify not in Git
git status TogolesAssociationSystem.API\appsettings.Production.json

# Deploy (if not in .gitignore)
git add TogolesAssociationSystem.API\appsettings.Production.json
git commit -m "Configure production settings"
git push origin master
```

## ✅ Verification

After deployment:

1. **Check Azure logs:**
```powershell
az webapp log tail --name togolesesolidarityapi --resource-group togosolidarity-rg
```

Should see:
```
Production mode: Loading appsettings.Production.json
Configuration loaded successfully
```

2. **Test API:**
```
https://togolesesolidarityapi-dxanh3ckcwfxfeds.centralindia-01.azurewebsites.net/swagger
```

Should work without 500.30 error ✅

## 🆘 Troubleshooting

### Still getting 500.30?

**Check if file was deployed:**
```powershell
# Via Azure Portal
# App Service → Advanced Tools (Kudu) → Debug console → CMD
# Navigate to: D:\home\site\wwwroot
# Look for: appsettings.Production.json
```

### File not there?

**Option 1:** Ensure not in .gitignore
**Option 2:** Use Azure App Service Configuration instead:
```powershell
.\one-time-azure-setup-production.ps1
```

### Empty values in deployed file?

**This means:** Workflow needs to inject secrets.

**Fix:** Add build step to create file from GitHub Secrets (see above).

---

## 📝 Summary

You chose the **right approach** by creating `appsettings.Production.json`!

**Next steps:**
1. ✅ Run `.\configure-production-appsettings.ps1`
2. ✅ Verify `.gitignore` (don't commit real secrets!)
3. ✅ Deploy to Azure
4. ✅ Test your API

Your setup is more maintainable and follows .NET best practices! 🎉
