# Enable Basic Authentication for Azure App Service

## Method 1: Azure Portal (GUI)

1. **Go to Azure Portal**: https://portal.azure.com
2. **Navigate to**: App Services → `togolesesolidarityapi`
3. **In left menu, go to**: Settings → **Configuration**
4. **Click on**: General settings tab
5. **Scroll down** to find "Basic Auth Publishing Credentials"
6. **Set SCM Basic Auth** to: **On**
7. **Set FTP Basic Auth** to: **On** (if needed)
8. **Click Save** at the top
9. **Wait a moment** for settings to apply
10. **Now try "Get publish profile"** again

## Method 2: Azure CLI

```powershell
# Login to Azure
az login

# Enable basic auth for SCM (deployment)
az resource update `
  --resource-group togosolidarity-rg `
  --name scm `
  --namespace Microsoft.Web `
  --resource-type basicPublishingCredentialsPolicies `
  --parent sites/togolesesolidarityapi `
  --set properties.allow=true

# Enable basic auth for FTP
az resource update `
  --resource-group togosolidarity-rg `
  --name ftp `
  --namespace Microsoft.Web `
  --resource-type basicPublishingCredentialsPolicies `
  --parent sites/togolesesolidarityapi `
  --set properties.allow=true
```

## Method 3: Azure PowerShell

```powershell
# Login
Connect-AzAccount

# Get the resource
$webApp = Get-AzWebApp -ResourceGroupName togosolidarity-rg -Name togolesesolidarityapi

# Enable basic auth
Set-AzWebApp -ResourceGroupName togosolidarity-rg `
  -Name togolesesolidarityapi `
  -ScmPublishingCredentialsEnabled $true
```

## ⚠️ If You Don't Have Permission

If you get an error like "Forbidden" or "Unauthorized", you need to:
1. Contact your Azure administrator
2. Request "Contributor" or "Owner" role on the App Service
3. OR ask them to enable basic auth for you
4. OR ask them to get the publish profile for you

## 🔐 Security Note

Basic authentication is being disabled by default for security reasons. Consider:
- Only enable it temporarily to get the publish profile
- Disable it again after getting the credentials
- OR use the alternative deployment method (see Option 2)

## ✅ After Enabling

Once enabled:
1. Go back to App Service Overview
2. Click "Get publish profile"
3. Download should work now
4. Follow the previous instructions to add to GitHub Secrets
