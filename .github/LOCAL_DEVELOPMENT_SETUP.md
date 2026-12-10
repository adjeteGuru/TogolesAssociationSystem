# 🔧 Running Blazor WASM and API Locally

## ✅ Problem Fixed!

Your Blazor app was configured to always call the **production Azure API** instead of your **local API** during development.

## 🎯 What Changed

### Before (Broken):
```csharp
// Hardcoded to production - wrong for local dev!
client.BaseAddress = new Uri("https://togolesesolidarityapi-...azurewebsites.net/");
```

### After (Fixed):
```csharp
// Switches based on environment
var apiBaseAddress = builder.HostEnvironment.IsDevelopment()
    ? "https://localhost:7203/"  // ← Local API
    : "https://togolesesolidarityapi-...azurewebsites.net/";  // ← Production API

client.BaseAddress = new Uri(apiBaseAddress);
```

## 🚀 How to Run Locally

### Option 1: Run Both Projects in Visual Studio (Recommended)

1. **Set Multiple Startup Projects:**
   - Right-click on **Solution** in Solution Explorer
   - **"Set Startup Projects..."**
   - Select **"Multiple startup projects"**
   - Set both to **Start**:
     - ✅ `TogolesAssociationSystem.API` → **Start**
     - ✅ `TogoleseSolidarity.Web` → **Start**
   - Click **OK**

2. **Press F5 or Click Start**
   - API will start at: `https://localhost:7203`
   - Blazor app will start at: `https://localhost:7214`
   - Browser opens to Blazor app

3. **Test Login:**
   - Navigate to login page
   - Enter credentials
   - Check browser DevTools → Network tab
   - Should see request to: `https://localhost:7203/api/authentication/login` ✅

### Option 2: Run Projects Separately

**Terminal 1 - API:**
```powershell
cd TogolesAssociationSystem.API
dotnet run
```

**Terminal 2 - Blazor:**
```powershell
cd TogoleseSolidarity.Web
dotnet run
```

Then open browser to: `https://localhost:7214`

## 🔍 How It Works

### Development (Running Locally)
```
Blazor WASM (https://localhost:7214)
       ↓
   API Request
       ↓
Local API (https://localhost:7203)  ← Uses this!
       ↓
   Response
       ↓
Blazor WASM displays data
```

### Production (Deployed to Azure)
```
Blazor WASM (https://thankful-moss-00aa88100.2.azurestaticapps.net)
       ↓
   API Request
       ↓
Azure API (https://togolesesolidarityapi-...azurewebsites.net)  ← Uses this!
       ↓
   Response
       ↓
Blazor WASM displays data
```

## ✅ Environment Detection

The code automatically detects the environment:

```csharp
builder.HostEnvironment.IsDevelopment()
```

**Returns:**
- ✅ `true` when running locally (F5 in Visual Studio)
- ❌ `false` when deployed to Azure Static Web App

## 📋 Required Configuration for Local API

Make sure your local API has these settings in `appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnectionString": "Server=(localdb)\\MSSQLLocalDB;Database=UkTogoAssDB;Trusted_Connection=True;"
  },
  "signingkey-secret": "your-base64-key-here"
}
```

### Generate a signing key for local dev:
```powershell
$bytes = New-Object byte[] 32
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$key = [Convert]::ToBase64String($bytes)
Write-Host $key
```

Add this to `TogolesAssociationSystem.API\appsettings.Development.json`:
```json
{
  "signingkey-secret": "paste-the-key-here"
}
```

## 🆘 Troubleshooting

### 1. API Not Starting
```
Error: Unable to configure HTTPS endpoint
```

**Solution:** Trust the development certificate:
```powershell
dotnet dev-certs https --trust
```

### 2. CORS Error
```
Access to fetch at 'https://localhost:7203/api/...' blocked by CORS
```

**Check:**
- API `Program.cs` allows `https://localhost:7214` in CORS (already configured ✅)
- Both apps are running (API must be running!)

### 3. 500.30 Error on Local API
```
HTTP Error 500.30 - Internal Server Error
```

**Check:**
- `appsettings.Development.json` has `signingkey-secret`
- Database connection string is correct
- Run migrations: `dotnet ef database update`

### 4. Still Calling Production API
```
Network tab shows: ...azurewebsites.net
```

**Solution:**
- Clean and rebuild solution
- Restart Visual Studio
- Clear browser cache
- Hard refresh: Ctrl+Shift+R

### 5. API Returns 401 Unauthorized
```
Failed to authenticate user
```

**Check:**
- `signingkey-secret` is the same in both:
  - API: `appsettings.Development.json`
  - Must be a Base64-encoded 32-byte key

## 🎓 Understanding the Setup

### Two HttpClients

Your Blazor app uses **two HttpClients**:

1. **AuthAPI** (Login/Logout/Refresh)
   - Used by `AuthService`
   - Includes browser credentials for cookies
   - No Bearer token

2. **AuthedAPI** (All other API calls)
   - Used by app services
   - Includes `AuthMessageHandler` (adds Bearer token)
   - Automatically refreshes expired tokens

### Both now use the same `apiBaseAddress`:
```csharp
var apiBaseAddress = builder.HostEnvironment.IsDevelopment()
    ? "https://localhost:7203/"
    : "https://togolesesolidarityapi-...azurewebsites.net/";
```

## 📊 Quick Reference

| Environment | Blazor URL | API URL | Configured In |
|-------------|-----------|---------|---------------|
| **Local Dev** | https://localhost:7214 | https://localhost:7203 | launchSettings.json |
| **Production** | https://thankful-moss-...azurestaticapps.net | https://togolesesolidarityapi-...azurewebsites.net | Azure deployment |

## ✅ Verification Steps

After starting both projects:

1. **Open browser DevTools** (F12)
2. **Go to Network tab**
3. **Navigate to login page**
4. **Try to login**
5. **Check the request URL:**
   - ✅ Should be: `https://localhost:7203/api/authentication/login`
   - ❌ Should NOT be: `...azurewebsites.net...`

## 🎉 Summary

- ✅ Blazor app now uses **local API** when running locally
- ✅ Blazor app uses **Azure API** when deployed to production
- ✅ Automatic detection - no manual switching needed
- ✅ Both apps run together in Visual Studio

---

**You can now develop and test locally before deploying to Azure!** 🚀
