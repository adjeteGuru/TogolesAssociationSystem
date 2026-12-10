# 🎯 Production vs Development Environment Configuration

## Understanding the Difference

Your API behaves differently based on `ASPNETCORE_ENVIRONMENT`:

```csharp
if (!builder.Environment.IsDevelopment())  // Production/Staging
{
    // Tries to use Key Vault
    string? keyVaultUri = builder.Configuration["KeyVault:VaultUri"];
    
    if (!string.IsNullOrWhiteSpace(keyVaultUri))
    {
        // Connect to Key Vault
    }
    else
    {
        // Fall back to App Service Configuration
    }
}
else  // Development
{
    // Uses appsettings.json / App Service Configuration directly
}
```

## 🔄 Two Approaches

### Option 1: Production Environment WITHOUT Key Vault ⭐ (Recommended)

**Use:** `one-time-azure-setup-production.ps1`

**Configuration:**
```
ASPNETCORE_ENVIRONMENT = Production
KeyVault:VaultUri = (empty or not set)
signingkey-secret = (in App Service Configuration)
ConnectionStrings = (in App Service Configuration)
```

**How it works:**
```
1. App starts in Production mode
2. Checks KeyVault:VaultUri → Empty
3. Logs: "Key Vault URI not configured. Using App Service Configuration."
4. Reads all secrets from App Service Configuration ✅
```

**Pros:**
- ✅ Simpler (no Key Vault setup needed)
- ✅ Still secure (App Service Config is encrypted)
- ✅ Easier to manage
- ✅ No additional Azure resources
- ✅ No Key Vault permissions needed

**Cons:**
- ⚠️ Less separation of concerns
- ⚠️ Harder to share secrets across multiple apps

### Option 2: Development Environment (Workaround)

**Use:** `one-time-azure-setup.ps1` (original)

**Configuration:**
```
ASPNETCORE_ENVIRONMENT = Development
signingkey-secret = (in App Service Configuration)
ConnectionStrings = (in App Service Configuration)
```

**How it works:**
```
1. App starts in Development mode
2. Skips Key Vault check entirely
3. Reads all secrets from App Service Configuration ✅
```

**Pros:**
- ✅ Simplest (completely skips Key Vault logic)
- ✅ Works immediately

**Cons:**
- ⚠️ Running "Development" in production (not ideal)
- ⚠️ May enable additional logging/debugging features
- ⚠️ Less professional

### Option 3: Production WITH Key Vault (Most Secure)

**Configuration:**
```
ASPNETCORE_ENVIRONMENT = Production
KeyVault:VaultUri = https://your-keyvault.vault.azure.net/
signingkey-secret = (in Key Vault)
ConnectionStrings = (in Key Vault or App Service)
```

**Setup required:**
1. Create Azure Key Vault
2. Configure Managed Identity for App Service
3. Add secrets to Key Vault
4. Grant App Service access to Key Vault

**Pros:**
- ✅ Most secure
- ✅ Centralized secret management
- ✅ Audit logging
- ✅ Secret rotation support
- ✅ Share secrets across multiple apps

**Cons:**
- ⚠️ More complex setup
- ⚠️ Additional Azure resource (costs money)
- ⚠️ Requires Managed Identity configuration

## 📊 Comparison

| Aspect | Dev Env | Prod (No Vault) | Prod (With Vault) |
|--------|---------|-----------------|-------------------|
| **Complexity** | Very Simple | Simple | Complex |
| **Security** | Good | Good | Excellent |
| **Cost** | Free | Free | ~$0.03/10k ops |
| **Setup Time** | 2 min | 2 min | 30 min |
| **Maintenance** | Easy | Easy | Medium |
| **Best For** | Testing | Most apps | Enterprise |

## ✅ Recommended: Option 1 (Production without Key Vault)

For your use case (single app, straightforward deployment), I recommend:

**Use:** `.\one-time-azure-setup-production.ps1`

This gives you:
- ✅ Proper Production environment
- ✅ Simple configuration
- ✅ Secure storage (App Service Config is encrypted)
- ✅ No additional resources needed

## 🚀 Quick Setup

```powershell
# For Production without Key Vault (recommended)
.\one-time-azure-setup-production.ps1

# OR for Development workaround (if having issues)
.\one-time-azure-setup.ps1
```

## 🔍 How to Check Current Configuration

```powershell
# Check current environment
az webapp config appsettings list `
  --name togolesesolidarityapi `
  --resource-group togosolidarity-rg `
  --query "[?name=='ASPNETCORE_ENVIRONMENT']"

# Check if Key Vault is configured
az webapp config appsettings list `
  --name togolesesolidarityapi `
  --resource-group togosolidarity-rg `
  --query "[?name=='KeyVault__VaultUri']"
```

## 🔧 Switching Between Options

### Switch to Production (without Key Vault):
```powershell
.\one-time-azure-setup-production.ps1
```

### Switch to Development workaround:
```powershell
.\one-time-azure-setup.ps1
```

### Set up Key Vault (advanced):
```powershell
# Would need to create comprehensive Key Vault setup script
# Contact me if you need this!
```

## 📝 What Each Script Does

### `one-time-azure-setup-production.ps1`
```powershell
$settings = @{
    "ASPNETCORE_ENVIRONMENT" = "Production"
    "KeyVault__VaultUri" = ""  # Empty = skip Key Vault
    "signingkey-secret" = "..."
    # ... other settings
}
```

### `one-time-azure-setup.ps1`
```powershell
$settings = @{
    "ASPNETCORE_ENVIRONMENT" = "Development"  # Skips Key Vault check
    "signingkey-secret" = "..."
    # ... other settings
}
```

## ✅ Verification

After running either script:

1. **Check settings:**
```powershell
az webapp config appsettings list `
  --name togolesesolidarityapi `
  --resource-group togosolidarity-rg `
  --output table
```

2. **Check logs:**
```powershell
az webapp log tail `
  --name togolesesolidarityapi `
  --resource-group togosolidarity-rg
```

Should see either:
- "Development mode: Using secrets from appsettings.json" (Dev)
- "Key Vault URI not configured. Using App Service Configuration." (Prod without vault)
- "Azure Key Vault configured successfully" (Prod with vault)

3. **Test API:**
- Go to: https://togolesesolidarityapi-dxanh3ckcwfxfeds.centralindia-01.azurewebsites.net/swagger
- Should load without 500.30 error ✅

## 🎯 My Recommendation

**Use Production environment without Key Vault:**

```powershell
.\one-time-azure-setup-production.ps1
```

**Why:**
- ✅ Proper environment setting
- ✅ Simple to manage
- ✅ Secure enough for most apps
- ✅ No additional costs
- ✅ Can upgrade to Key Vault later if needed

**You can always add Key Vault later if you need:**
- Multiple apps sharing secrets
- Audit logging requirements
- Automated secret rotation
- Enterprise compliance needs

---

**Run `.\one-time-azure-setup-production.ps1` now for proper Production configuration!** 🚀
