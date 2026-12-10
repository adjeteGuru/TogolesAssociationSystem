# 🚨 500 Internal Server Error on Login

## The Error

```
URL: /api/authentication/login
Method: POST
Status: 500 Internal Server Error
```

## 🎯 Most Common Causes

### 1. Missing Configuration (90% of cases)

Your API requires these settings to work:
- `signingkey-secret` - JWT signing key
- `WebConnectionString` - Database connection
- `Stripe__*` settings
- `ASPNETCORE_ENVIRONMENT`

**If you haven't run the setup script, this is likely the problem!**

### 2. Database Connection Issues

The login endpoint:
1. Queries the database for the user
2. Verifies password
3. Creates JWT token
4. Stores refresh token in database

**If database is unreachable → 500 error**

### 3. JWT Signing Key Issues

Your `AuthenticationController` tries to create a JWT token:
```csharp
string signingKey = builder.Configuration["signingkey-secret"]
    ?? throw new InvalidOperationException("Not found");  // ← This throws 500!
```

## ✅ Quick Fix (Run These in Order)

### Step 1: Diagnose the Issue
```powershell
.\diagnose-login-error.ps1
```

This checks:
- ✅ All required app settings
- ✅ Database connection string
- ✅ App service status
- ✅ Recent error logs

### Step 2: Fix Missing Configuration

If diagnosis shows missing settings:
```powershell
.\one-time-azure-setup.ps1
```

This configures:
- ✅ `signingkey-secret`
- ✅ `WebConnectionString`
- ✅ All Stripe settings
- ✅ Environment variables

### Step 3: Test Database Connection

If database might be the issue:
```powershell
.\test-azure-sql-connection.ps1
```

### Step 4: Apply Migrations

If database is accessible but missing tables:
```powershell
.\apply-azure-migrations.ps1
```

## 🔍 Manual Debugging

### Check Configuration in Azure Portal

1. **Go to:** https://portal.azure.com
2. **Navigate to:** togolesesolidarityapi → Configuration
3. **Verify these exist:**
   - Application Settings → `signingkey-secret`
   - Connection strings → `WebConnectionString`

### Watch Live Logs

```powershell
# Start log stream
az webapp log tail `
  --name togolesesolidarityapi `
  --resource-group togosolidarity-rg

# Then try to login and watch for errors
```

### Check Specific Logs

```powershell
# Download all logs
az webapp log download `
  --name togolesesolidarityapi `
  --resource-group togosolidarity-rg `
  --log-file api-logs.zip

# Extract and search
Expand-Archive api-logs.zip -DestinationPath ./logs
Get-Content ./logs/**/*.txt | Select-String -Pattern "error|exception" -Context 3
```

## 🆘 Common Error Messages & Solutions

### Error: "JWT signing key not found"
```
InvalidOperationException: JWT signing key 'signingkey-secret' not found
```

**Solution:**
```powershell
.\one-time-azure-setup.ps1
```

### Error: "Cannot open database"
```
SqlException: Cannot open database "togosolidaritydb" requested by the login
```

**Solutions:**

1. Check firewall rules:
```powershell
# Add your IP to Azure SQL firewall
az sql server firewall-rule create `
  --resource-group togosolidarity-rg `
  --server togosolidarityserver `
  --name AllowMyIP `
  --start-ip-address YOUR_IP `
  --end-ip-address YOUR_IP
```

2. Allow Azure services:
```powershell
az sql server firewall-rule create `
  --resource-group togosolidarity-rg `
  --server togosolidarityserver `
  --name AllowAzureServices `
  --start-ip-address 0.0.0.0 `
  --end-ip-address 0.0.0.0
```

### Error: "Table 'Members' does not exist"
```
SqlException: Invalid object name 'Members'
```

**Solution:**
```powershell
.\apply-azure-migrations.ps1
```

### Error: "Password hash is null"
```
ArgumentNullException: Value cannot be null. (Parameter 'passwordHash')
```

**Cause:** Member exists in database but has no password

**Solution:** Re-register the user or update database directly

## 📊 Troubleshooting Flowchart

```
500 Error on Login
  ↓
Run: .\diagnose-login-error.ps1
  ↓
Missing settings? → Run: .\one-time-azure-setup.ps1
  ↓
Database issue? → Run: .\test-azure-sql-connection.ps1
  ↓
Missing tables? → Run: .\apply-azure-migrations.ps1
  ↓
Still failing? → Check live logs (see below)
```

## 🔧 Advanced Debugging

### Enable Detailed Logging

Add to Azure App Service Configuration:
```
Logging__LogLevel__Default = Debug
Logging__LogLevel__Microsoft.AspNetCore = Debug
```

Then restart and check logs.

### Test API Locally

If all else fails, test locally to isolate the issue:

1. **Run API locally:**
```powershell
cd TogolesAssociationSystem.API
dotnet run
```

2. **Update Blazor to use local API:**
Already configured in `Program.cs` - just run both locally!

3. **Try login:**
- Should work locally if configuration is correct
- Helps identify if it's an Azure-specific issue

## ✅ Verification Steps

After fixing:

1. **Check configuration:**
```powershell
az webapp config appsettings list `
  --name togolesesolidarityapi `
  --resource-group togosolidarity-rg `
  --query "[?name=='signingkey-secret']"
```

Should return a value ✅

2. **Test login:**
- Go to: https://thankful-moss-00aa88100.2.azurestaticapps.net/authentication/login
- Enter credentials
- Should login successfully ✅

3. **Check response:**
- Open DevTools → Network tab
- POST to `/api/authentication/login`
- Status should be: **200 OK** ✅

## 📝 Expected Login Flow

When working correctly:

```
1. Blazor sends POST to /api/authentication/login
   ↓
2. API receives request
   ↓
3. Queries database for user by email
   ↓
4. Verifies password hash
   ↓
5. Generates JWT token (uses signingkey-secret)
   ↓
6. Creates refresh token
   ↓
7. Stores refresh token in database
   ↓
8. Returns: { accessToken: "..." } ✅
   ↓
9. Blazor stores token
   ↓
10. User is logged in ✅
```

## 🎯 Quick Reference

| Issue | Command | Fix |
|-------|---------|-----|
| Missing config | `.\diagnose-login-error.ps1` | `.\one-time-azure-setup.ps1` |
| Database issue | `.\test-azure-sql-connection.ps1` | Fix firewall/connection |
| Missing tables | Check migrations | `.\apply-azure-migrations.ps1` |
| Need logs | `az webapp log tail ...` | Check error details |

---

## 🚀 Quick Action Plan

**Run these in order:**

```powershell
# 1. Diagnose
.\diagnose-login-error.ps1

# 2. If missing config
.\one-time-azure-setup.ps1

# 3. If database issues
.\test-azure-sql-connection.ps1
.\apply-azure-migrations.ps1

# 4. Test login again
# Should work now! ✅
```

---

**Most likely fix: Run `.\one-time-azure-setup.ps1` if you haven't already!** 🎯
