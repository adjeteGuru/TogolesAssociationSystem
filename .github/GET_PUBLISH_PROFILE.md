# Get Azure App Service Publish Profile

## 📋 Steps to Get Publish Profile

### Option 1: Azure Portal (Easiest)

1. **Go to Azure Portal**: https://portal.azure.com
2. **Navigate to your App Service**:
   - Search for "App Services"
   - Click on `togolesesolidarityapi`
3. **Download Publish Profile**:
   - Click **"Get publish profile"** in the top menu
   - Or go to **Overview** → **Download publish profile**
   - This downloads a `.PublishSettings` file
4. **Open the file** in a text editor (Notepad, VS Code)
5. **Copy the entire contents** (it's XML)

### Option 2: Azure CLI

```powershell
# Login to Azure
az login

# Get the publish profile
az webapp deployment list-publishing-profiles --name togolesesolidarityapi --resource-group <your-resource-group> --xml
```

## 🔐 Add to GitHub Secrets

1. **Go to your GitHub repository**: https://github.com/adjeteGuru/TogolesAssociationSystem
2. **Settings** → **Secrets and variables** → **Actions**
3. **Click "New repository secret"**
4. **Name**: `AZURE_API_PUBLISH_PROFILE`
5. **Value**: Paste the entire XML content from the publish profile file
6. **Click "Add secret"**

## ✅ What the Publish Profile Contains

The publish profile XML looks like this:
```xml
<publishData>
  <publishProfile
    profileName="togolesesolidarityapi - Web Deploy"
    publishMethod="MSDeploy"
    publishUrl="togolesesolidarityapi.scm.azurewebsites.net:443"
    msdeploySite="togolesesolidarityapi"
    userName="$togolesesolidarityapi"
    userPWD="..."
    ...
  />
  ...
</publishData>
```

This contains authentication credentials for deploying to your App Service.

## 📝 Security Notes

- ⚠️ **Never commit** the publish profile to your repository
- ✅ Always store it in GitHub Secrets
- 🔄 Regenerate if compromised:
  1. Azure Portal → App Service → Deployment Center
  2. Click "Manage publish profile"
  3. Click "Reset publish profile"

## 🎯 After Adding the Secret

Once you've added `AZURE_API_PUBLISH_PROFILE` to GitHub Secrets:

1. **Commit the workflow fix** (already done - deploy-api.yml now uses publish profile)
2. **Push to GitHub**
3. **Re-run the workflow**
4. **It should deploy successfully!** ✅

## 🚀 Quick Commands

```powershell
# 1. Get your resource group name
az webapp show --name togolesesolidarityapi --query resourceGroup -o tsv

# 2. Download publish profile
$rg = "your-resource-group-name"
az webapp deployment list-publishing-profiles --name togolesesolidarityapi --resource-group $rg --xml > publish-profile.xml

# 3. Open the file
notepad publish-profile.xml

# 4. Copy the contents and add to GitHub Secrets
```

## ❓ Don't Know Your Resource Group?

```powershell
# List all App Services
az webapp list --query "[].{Name:name, ResourceGroup:resourceGroup, Location:location}" -o table

# Find togolesesolidarityapi in the list
```

## ✅ Verification

After adding the secret, verify it exists:
1. Go to: https://github.com/adjeteGuru/TogolesAssociationSystem/settings/secrets/actions
2. You should see: `AZURE_API_PUBLISH_PROFILE`
3. It should show "Updated X seconds/minutes ago"

---

**Need help?** The publish profile is the easiest and most secure way to deploy to Azure App Service from GitHub Actions!
