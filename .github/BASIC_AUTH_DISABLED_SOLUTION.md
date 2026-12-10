# 🚨 "Basic Authentication is Disabled" - What to Do?

## Your Situation

When you click "Get publish profile" in Azure Portal, you see:
```
Basic authentication is disabled
```

This is a **security feature**. Here are your options:

## 🎯 Quick Decision Guide

### Do You Have Azure Administrator Access?
```
YES → Use Option 1 (Enable Basic Auth - Easiest)
NO  → Use Option 2 (Service Principal) OR ask admin for help
```

## Option 1: Enable Basic Auth (Easiest - If You Have Permission)

### ✅ Pros:
- Quick and simple
- Just need to flip a setting
- Get publish profile immediately

### ❌ Cons:
- Need admin permissions
- Slightly less secure (but fine for single app)

### 📋 How To:
1. **Follow**: `.github\ENABLE_BASIC_AUTH.md`
2. **Summary**:
   - App Service → Configuration → General settings
   - Turn on "SCM Basic Auth"
   - Click Save
   - Download publish profile
   - Add to GitHub Secrets

**Time Required**: 5 minutes

## Option 2: Use Service Principal (Current Workflow Already Supports This!)

### ✅ Pros:
- More secure
- Fine-grained permissions
- Recommended by Microsoft

### ❌ Cons:
- Requires subscription contributor access
- More setup steps
- Need to manage credentials

### 📋 How To:
1. **Follow**: `.github\SETUP_SERVICE_PRINCIPAL.md`
2. **Summary**:
   - Create service principal with Azure CLI
   - Get JSON output
   - Add as `AZURE_CREDENTIALS` to GitHub Secrets
   - Your workflow already uses this!

**Time Required**: 10-15 minutes

## ⚡ Quick Start Commands

### Option 1: Check if You Can Enable Basic Auth
```powershell
# Login to Azure
az login

# Try to update the setting
az resource update `
  --resource-group togosolidarity-rg `
  --name scm `
  --namespace Microsoft.Web `
  --resource-type basicPublishingCredentialsPolicies `
  --parent sites/togolesesolidarityapi `
  --set properties.allow=true
```

**If this works**: Download publish profile and continue with original plan
**If this fails**: You need to use Option 2

### Option 2: Create Service Principal
```powershell
# Get your subscription ID
$subId = az account show --query id --output tsv

# Create service principal
az ad sp create-for-rbac `
  --name "GitHubActions-TogoleseSolidarity" `
  --role Contributor `
  --scopes /subscriptions/$subId/resourceGroups/togosolidarity-rg `
  --sdk-auth
```

**Copy the JSON output** and add it to GitHub Secrets as `AZURE_CREDENTIALS`

## 🆘 If You Don't Have Permissions

### Contact Your Azure Administrator and Ask:

**Option A**: "Can you enable Basic Auth Publishing Credentials for togolesesolidarityapi?"
- Explain you need to deploy via GitHub Actions
- It's just for this one App Service
- Can be disabled after getting credentials

**Option B**: "Can you create a service principal for GitHub Actions?"
- Share `.github\SETUP_SERVICE_PRINCIPAL.md` with them
- Ask them to follow the steps
- They give you the JSON to add to GitHub

**Option C**: "Can you give me Contributor access to togosolidarity-rg resource group?"
- Then you can do either Option 1 or 2 yourself

## 📊 Comparison

| Aspect | Option 1: Basic Auth | Option 2: Service Principal |
|--------|---------------------|----------------------------|
| Setup Time | 5 min | 15 min |
| Permissions Needed | App Service Contributor | Subscription Contributor |
| Security | Good | Better |
| Maintenance | None | Rotate every 90 days |
| Best For | Single app deployment | Enterprise/Multi-app |
| Your Workflow | Need to update workflow | Already configured! |

## ✅ Recommendation

**If you have the permissions**: Try Option 1 first (simpler)

**If Option 1 fails or you need better security**: Use Option 2

**If you don't have permissions**: Ask your admin for help with either option

## 🚀 Next Steps

Choose your option and follow the corresponding guide:
- **Option 1**: `.github\ENABLE_BASIC_AUTH.md`
- **Option 2**: `.github\SETUP_SERVICE_PRINCIPAL.md`

Both will get your deployment working! 🎉
