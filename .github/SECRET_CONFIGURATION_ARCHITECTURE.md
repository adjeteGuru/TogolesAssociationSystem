# 🔐 Secret Configuration Architecture

## Configuration Priority Order

When your API starts, it loads configuration from multiple sources in this **priority order** (highest to lowest):

```
1. Azure App Service Configuration (Environment Variables)  ← HIGHEST PRIORITY ✅
   ↓ (overrides)
2. Azure Key Vault Secrets (if configured)
   ↓ (overrides)
3. appsettings.{Environment}.json
   ↓ (overrides)
4. appsettings.json  ← LOWEST PRIORITY
```

## 🎯 How Secrets Are Loaded

### Development Environment
```
Local Machine
  ↓
appsettings.Development.json (signingkey-secret)
  ↓
Program.cs reads: builder.Configuration["signingkey-secret"]
  ↓
✅ Secret loaded!
```

### Production Environment (Current Setup)
```
Azure App Service
  ↓
1. Check App Service Configuration ← You configured this with one-time-azure-setup.ps1
  ↓ (if not found)
2. Check Key Vault (if VaultUri is set and accessible)
  ↓ (if not found)
3. Check appsettings.json
  ↓
Program.cs reads: builder.Configuration["signingkey-secret"]
  ↓
✅ Secret loaded from App Service Configuration!
```

## 📋 Current Configuration Sources

### signingkey-secret
```
Development:  appsettings.Development.json (add it here)
Production:   Azure App Service Configuration ✅ (already set via script)
Fallback:     Azure Key Vault (if KeyVault:VaultUri is configured)
```

### Database Connection String
```
Development:  appsettings.Development.json → DefaultConnectionString
Production:   Azure App Service → WebConnectionString ✅ (already set)
```

### Stripe API Keys
```
Development:  appsettings.json → Stripe section
Production:   Azure App Service Configuration ✅ (already set)
```

## 🔧 Refactored Program.cs Changes

### What Was Improved

**Before:**
```csharp
// ❌ Key Vault configured TWICE (lines 45-53 and 156-167)
// ❌ Inconsistent environment checking
// ❌ Unclear error messages
// ❌ No logging of where secrets come from
```

**After:**
```csharp
// ✅ Key Vault configured ONCE (early in startup)
// ✅ Consistent environment checking (builder.Environment)
// ✅ Clear error messages with helpful hints
// ✅ Logging shows where secrets are loaded from
// ✅ Graceful fallback if Key Vault unavailable
```

### Key Improvements

1. **Single Key Vault Configuration**
   - Configured once at startup (lines 10-45)
   - Removed duplicate configuration
   - Handles errors gracefully

2. **Better Secret Loading**
   ```csharp
   // Now with clear priority order and logging
   string? signingKey = builder.Configuration["signingkey-secret"];
   
   if (string.IsNullOrWhiteSpace(signingKey))
   {
       // Helpful error message tells you WHERE to add it!
       throw new InvalidOperationException(...);
   }
   ```

3. **Graceful Fallbacks**
   - If Key Vault fails → Falls back to App Service Configuration ✅
   - If App Service config missing → Falls back to appsettings.json
   - Logs where each secret comes from

## 🎯 How It Works in Your Setup

### Startup Sequence

1. **App starts in Azure**
   ```
   ASPNETCORE_ENVIRONMENT = Development (you set this)
   ```

2. **Configuration loads:**
   ```
   - Load appsettings.json
   - Load appsettings.Development.json (if exists)
   - Try to load Key Vault (skipped - you're in Development mode)
   - Load App Service Configuration (environment variables)
   ```

3. **Secrets loaded from App Service Configuration:**
   ```csharp
   builder.Configuration["signingkey-secret"]
   // Returns: Value from Azure App Service Configuration
   // Set by: one-time-azure-setup.ps1
   ```

## 📊 Configuration Sources Summary

| Secret | Dev Source | Production Source | Set By |
|--------|-----------|-------------------|--------|
| `signingkey-secret` | appsettings.Dev.json | App Service Config ✅ | one-time-azure-setup.ps1 |
| `WebConnectionString` | appsettings.Dev.json | App Service Config ✅ | one-time-azure-setup.ps1 |
| `Stripe__SecretKey` | appsettings.json | App Service Config ✅ | one-time-azure-setup.ps1 |
| `ASPNETCORE_ENVIRONMENT` | Launchsettings.json | App Service Config ✅ | one-time-azure-setup.ps1 |

## 🔐 Key Vault vs App Service Configuration

### When to Use Key Vault

✅ **Use Key Vault when:**
- You have many apps sharing secrets
- You need audit logs for secret access
- You need secret rotation automation
- You need fine-grained access control
- Enterprise security requirements

### When to Use App Service Configuration

✅ **Use App Service Config when:** (Your current setup ✅)
- Single app deployment (you!)
- Simple secret management
- Quick to configure
- No additional Azure resources needed
- Easier to troubleshoot

**Your choice (App Service Configuration) is perfect for your use case!**

## 🚀 Best Practices

### ✅ Do's

1. **Never commit secrets to Git**
   ```json
   // ❌ Bad - in appsettings.json (committed to Git)
   {
     "signingkey-secret": "actual-key-here"
   }
   
   // ✅ Good - in App Service Configuration
   // Or in appsettings.Development.json (in .gitignore)
   ```

2. **Use different secrets for Dev/Prod**
   ```
   Development: Use test/dev keys
   Production:  Use production keys
   ```

3. **Rotate secrets periodically**
   ```
   Every 90 days:
   - Generate new signingkey-secret
   - Update in Azure App Service Configuration
   - Restart app
   ```

### ❌ Don'ts

1. **Don't hardcode secrets in code**
2. **Don't use the same secrets for dev and production**
3. **Don't share secrets via email or chat**

## 🔍 Troubleshooting

### If app fails to start with "signing key not found"

**Check in this order:**

1. **Azure App Service Configuration**
   ```powershell
   az webapp config appsettings list \
     --name togolesesolidarityapi \
     --resource-group togosolidarity-rg \
     --query "[?name=='signingkey-secret']"
   ```

2. **If missing, re-run setup:**
   ```powershell
   .\one-time-azure-setup.ps1
   ```

3. **Check logs:**
   ```powershell
   az webapp log tail \
     --name togolesesolidarityapi \
     --resource-group togosolidarity-rg
   ```

### If Key Vault fails to load

**Current setup: This is OK!** ✅
- You're using App Service Configuration as primary source
- Key Vault is optional fallback
- Error is logged but doesn't stop the app

## 📝 Summary

### Your Configuration Architecture

```
┌─────────────────────────────────────┐
│   Azure App Service                 │
│                                     │
│   Configuration (Environment Vars)  │ ← Primary source ✅
│   ├── signingkey-secret             │
│   ├── WebConnectionString           │
│   ├── Stripe__SecretKey             │
│   └── ASPNETCORE_ENVIRONMENT        │
│                                     │
│   Optional: Key Vault               │ ← Fallback (not configured)
│   (not used, but code supports it)  │
│                                     │
└─────────────────────────────────────┘
```

### Why This Is Good

1. ✅ **Simple** - No complex Key Vault setup needed
2. ✅ **Secure** - Secrets not in Git
3. ✅ **Flexible** - Can add Key Vault later if needed
4. ✅ **Maintainable** - Easy to update secrets
5. ✅ **Reliable** - No external dependencies

---

**Your secret configuration is well-architected! 🎉**
