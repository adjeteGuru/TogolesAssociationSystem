# Setup Service Principal for GitHub Actions (When Basic Auth is Disabled)

## Why You Need This

When basic authentication is disabled, you can't download the publish profile. Instead, you use a Service Principal with Azure AD authentication.

## 📋 Prerequisites

You need one of these roles in Azure:
- **Subscription Contributor** or higher
- **App Service Contributor** or higher
- **Owner** of the resource group

## 🚀 Setup Steps

### Step 1: Create Service Principal

Run this in PowerShell or Cloud Shell:

```powershell
# Login to Azure
az login

# Set variables
$subscriptionId = "<your-subscription-id>"
$resourceGroup = "togosolidarity-rg"
$appServiceName = "togolesesolidarityapi"
$servicePrincipalName = "GitHubActions-TogoleseSolidarity"

# Set active subscription
az account set --subscription $subscriptionId

# Create service principal and assign Contributor role to the resource group
$sp = az ad sp create-for-rbac `
  --name $servicePrincipalName `
  --role Contributor `
  --scopes /subscriptions/$subscriptionId/resourceGroups/$resourceGroup `
  --sdk-auth `
  --output json

# Display the output (save this!)
Write-Host $sp
```

### Step 2: Save the Output

The command will output JSON like this:
```json
{
  "clientId": "xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx",
  "clientSecret": "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
  "subscriptionId": "xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx",
  "tenantId": "xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx",
  "activeDirectoryEndpointUrl": "https://login.microsoftonline.com",
  "resourceManagerEndpointUrl": "https://management.azure.com/",
  "activeDirectoryGraphResourceId": "https://graph.windows.net/",
  "sqlManagementEndpointUrl": "https://management.core.windows.net:8443/",
  "galleryEndpointUrl": "https://gallery.azure.com/",
  "managementEndpointUrl": "https://management.core.windows.net/"
}
```

**⚠️ IMPORTANT: Copy and save this entire JSON! You'll need it next.**

### Step 3: Add to GitHub Secrets

1. Go to: https://github.com/adjeteGuru/TogolesAssociationSystem/settings/secrets/actions
2. Click "New repository secret"
3. Name: `AZURE_CREDENTIALS`
4. Value: Paste the entire JSON from Step 2
5. Click "Add secret"

### Step 4: Update Workflow (Already Done!)

Your workflow already uses `AZURE_CREDENTIALS`, so it should work once you add the secret.

## 🔍 Find Your Subscription ID

If you don't know your subscription ID:

```powershell
# List all subscriptions
az account list --output table

# Or get current subscription
az account show --query id --output tsv
```

## 🧪 Test the Service Principal

```powershell
# Login with service principal
az login --service-principal `
  --username <clientId> `
  --password <clientSecret> `
  --tenant <tenantId>

# Try to list the app service
az webapp show --name togolesesolidarityapi --resource-group togosolidarity-rg
```

## ⚠️ Troubleshooting

### Error: "Insufficient privileges"
- You need Subscription Contributor or higher
- Contact your Azure administrator

### Error: "Service principal already exists"
```powershell
# List existing service principals
az ad sp list --display-name GitHubActions-TogoleseSolidarity

# Delete if needed
az ad sp delete --id <appId-from-previous-command>

# Then create again
```

### Error in GitHub Actions: "client-id not found"
- Make sure you copied the ENTIRE JSON
- Verify the secret name is exactly: `AZURE_CREDENTIALS`
- Check there are no extra spaces or characters

## 🔐 Security Best Practices

1. **Limit Scope**: Only grant access to the specific resource group
2. **Rotate Secrets**: Regenerate the service principal every 90 days
3. **Use Separate SPs**: Different service principals for different environments

## 🔄 Rotate Service Principal Secret

To rotate (recommended every 90 days):

```powershell
# Reset the credential
$newCred = az ad sp credential reset `
  --name GitHubActions-TogoleseSolidarity `
  --sdk-auth `
  --output json

# Update GitHub secret with new JSON
```

## ✅ Verification

After adding the secret:
1. Go to: https://github.com/adjeteGuru/TogolesAssociationSystem/actions
2. Manually trigger the "Deploy API to Azure" workflow
3. Watch the "Login to Azure" step - it should succeed
4. Deployment should complete successfully

## 📚 Additional Resources

- [Azure Service Principals](https://docs.microsoft.com/en-us/azure/active-directory/develop/app-objects-and-service-principals)
- [GitHub Actions Azure Login](https://github.com/Azure/login)
- [Azure RBAC](https://docs.microsoft.com/en-us/azure/role-based-access-control/overview)
