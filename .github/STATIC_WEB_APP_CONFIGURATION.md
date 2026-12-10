# Azure Static Web App Configuration - Matching Existing Template

## Existing App (togolesesolidarityweb)
```json
{
    "name": "togolesesolidarityweb",
    "location": "eastasia",
    "sku": {
        "name": "Free",
        "tier": "Free"
    },
    "resourceGroup": "togosolidarity-rg",
    "defaultHostname": "thankful-moss-00aa88100.2.azurestaticapps.net",
    "provider": "GitHub"
}
```

## New App (togosolidaritenewweb) - Configuration

### Azure CLI Command
```bash
az staticwebapp create \
  --name togosolidaritenewweb \
  --resource-group togosolidarity-rg \
  --location eastasia \
  --sku Free
```

### PowerShell Command
```powershell
az staticwebapp create `
  --name togosolidaritenewweb `
  --resource-group togosolidarity-rg `
  --location eastasia `
  --sku Free
```

### Expected Configuration
```json
{
    "name": "togosolidaritenewweb",
    "location": "eastasia",
    "sku": {
        "name": "Free",
        "tier": "Free"
    },
    "resourceGroup": "togosolidarity-rg",
    "defaultHostname": "<generated>.azurestaticapps.net",
    "provider": "Other",  // For Azure DevOps deployment
    "deploymentAuthPolicy": "DeploymentToken"
}
```

## Key Configuration Matches

| Setting | Existing App | New App | Match |
|---------|-------------|---------|-------|
| **Location** | eastasia | eastasia | ✅ |
| **SKU Name** | Free | Free | ✅ |
| **SKU Tier** | Free | Free | ✅ |
| **Resource Group** | togosolidarity-rg | togosolidarity-rg | ✅ |
| **Deployment** | GitHub | Azure DevOps (Token) | ⚠️ Different source |
| **Cost** | $0/month | $0/month | ✅ |

## Deployment Differences

### Existing App (togolesesolidarityweb)
- **Deployment Source**: GitHub
- **Repository**: https://github.com/adjeteGuru/TogolesAssociationSystem
- **Branch**: master
- **Build Trigger**: Automatic on GitHub push

### New App (togosolidaritenewweb)
- **Deployment Source**: Azure DevOps (Manual)
- **Repository**: Azure DevOps (TogoSolidarity)
- **Branch**: master
- **Build Trigger**: Azure DevOps Pipeline (azure-pipelines-web.yml)
- **Authentication**: Deployment Token

## Quick Setup

### Method 1: Automated Script
```powershell
cd C:\Source\Repos\TogoSolidarity
.\create-static-web-app.ps1
```

### Method 2: Full Setup Script
```powershell
cd C:\Source\Repos\TogoSolidarity
.\setup-static-web-app-deployment.ps1
```

### Method 3: Manual Azure CLI
```powershell
# 1. Create the app
az staticwebapp create `
  --name togosolidaritenewweb `
  --resource-group togosolidarity-rg `
  --location eastasia `
  --sku Free

# 2. Get deployment token
az staticwebapp secrets list `
  --name togosolidaritenewweb `
  --resource-group togosolidarity-rg `
  --query "properties.apiKey" `
  --output tsv

# 3. Copy token and add to Azure DevOps pipeline variable:
# AZURE_STATIC_WEB_APPS_API_TOKEN
```

## Azure DevOps Pipeline Configuration

The `azure-pipelines-web.yml` is already configured for `togosolidaritenewweb`:

```yaml
variables:
  staticWebAppName: 'togosolidaritenewweb'

stages:
  - stage: Deploy
    jobs:
      - task: AzureStaticWebApp@0
        inputs:
          azure_static_web_apps_api_token: '$(AZURE_STATIC_WEB_APPS_API_TOKEN)'
          app_location: '$(System.ArtifactsDirectory)/web-drop/wwwroot'
          skip_app_build: true
```

## Cost Comparison

### Free Tier Limits (Both Apps)
- **Bandwidth**: 100 GB/month
- **Storage**: 0.5 GB
- **Custom domains**: 2
- **SSL**: Free (auto-provisioned)
- **Staging environments**: Unlimited
- **Function apps**: Not included (you have separate API)
- **Cost**: **$0.00/month**

### If You Need More (Standard Tier - Reference)
- **Bandwidth**: 100 GB included, then $0.15/GB
- **Storage**: 0.5 GB included, then $0.40/GB
- **Cost**: ~$9.00/month base

**Recommendation**: Stick with **Free tier** for both apps unless you exceed limits.

## Verification Steps

After creation, verify the app matches the template:

```powershell
# Get full configuration
az staticwebapp show `
  --name togosolidaritenewweb `
  --resource-group togosolidarity-rg `
  --output json

# Compare SKU
az staticwebapp show `
  --name togosolidaritenewweb `
  --resource-group togosolidarity-rg `
  --query "{name:name, location:location, sku:sku, defaultHostname:defaultHostname}" `
  --output table
```

Expected output:
```
Name                    Location    Sku         DefaultHostname
----------------------  ----------  ----------  ---------------------------------
togosolidaritenewweb   eastasia    Free (Free) <random>.azurestaticapps.net
```

## Troubleshooting

### Error: "Name already exists"
The name `togosolidaritenewweb` is already taken in your subscription.

**Fix**: Use a different name:
```powershell
.\create-static-web-app.ps1 -StaticWebAppName "togosolidarityweb2"
```

### Error: "Quota exceeded"
You've hit the Free tier limit (10 Static Web Apps per subscription).

**Fix**: Delete unused Static Web Apps:
```powershell
az staticwebapp list --output table
az staticwebapp delete --name <unused-app> --resource-group <rg>
```

### Error: "Resource group not found"
The resource group `togosolidarity-rg` doesn't exist.

**Fix**: Create it or use existing one:
```powershell
az group create --name togosolidarity-rg --location eastasia
```

## Summary

✅ **Same Location**: East Asia
✅ **Same SKU**: Free (no cost)
✅ **Same Resource Group**: togosolidarity-rg
✅ **Deployment Ready**: For Azure DevOps pipelines

Run the script and you'll have an identical configuration to your existing app, just optimized for Azure DevOps instead of GitHub!
