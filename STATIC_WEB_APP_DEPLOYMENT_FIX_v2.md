# 🔧 Azure Static Web App Deployment - Troubleshooting Failed Deployment

## Error: "The process '/usr/bin/bash' failed with exit code 1"

This error occurred during the Azure Static Web App deployment. Here's how we fixed it.

---

## ✅ **Root Cause**

The `app_location` path in the deployment task was incorrect. The pipeline was looking for files at:

❌ **Wrong**: `$(System.ArtifactsDirectory)/web-drop/wwwroot`

But the actual structure after downloading artifacts is:

✅ **Correct**: `$(System.ArtifactsDirectory)/web-drop/TogoleseSolidarity.Web/wwwroot`

### **Why This Happened**

When `dotnet publish` runs with `modifyOutputPath: false`, it preserves the project folder structure:

```
Build.ArtifactStagingDirectory/publish/
└── TogoleseSolidarity.Web/          ← Project name preserved
    └── wwwroot/
        ├── index.html
        ├── _framework/
        └── ...
```

When this is published as an artifact named `web-drop` and later downloaded, it becomes:

```
System.ArtifactsDirectory/web-drop/
└── TogoleseSolidarity.Web/          ← Still preserved
    └── wwwroot/
```

---

## 🔧 **Fixes Applied**

### **Fix 1: Corrected app_location Path**

**Before:**
```yaml
- task: AzureStaticWebApp@0
  inputs:
    app_location: '$(System.ArtifactsDirectory)/web-drop/wwwroot'  # ❌ Wrong
```

**After:**
```yaml
- task: AzureStaticWebApp@0
  inputs:
    app_location: '$(System.ArtifactsDirectory)/web-drop/TogoleseSolidarity.Web/wwwroot'  # ✅ Correct
```

### **Fix 2: Added Debug Step**

Added a debugging step to list artifact contents before deployment:

```yaml
- task: CmdLine@2
  displayName: 'Debug: List artifact structure'
  inputs:
    script: |
      echo "Listing System.ArtifactsDirectory:"
      ls -la $(System.ArtifactsDirectory)
      echo ""
      echo "Listing web-drop contents:"
      ls -la $(System.ArtifactsDirectory)/web-drop
```

This helps identify path issues in future runs.

---

## 🚀 **Re-run the Pipeline**

Now that the path is fixed:

1. **Commit the changes:**
   ```powershell
   git add azure-pipelines-web.yml
   git commit -m "Fix: Correct app_location path for Static Web App deployment"
   git push origin master
   ```

2. **Monitor the new run:**
   - Watch the "Debug: List artifact structure" step
   - Verify paths match expected structure
   - Deployment should now succeed

---

## 📋 **Other Common Causes (If Still Failing)**

### **Issue: Invalid Deployment Token**

**Symptoms:**
```
Error: 401 Unauthorized
Error: No matching Static Web App found
```

**Fix:**
```powershell
# Regenerate token
az staticwebapp secrets list `
  --name togosolidaritenewweb `
  --resource-group TogoSolidarity-RG `
  --query "properties.apiKey" `
  --output tsv

# Update in Azure DevOps: Pipelines → Variables → AZURE_STATIC_WEB_APPS_API_TOKEN
```

### **Issue: Missing wwwroot Contents**

**Symptoms:**
```
Error: No files found to deploy
Error: App location is empty
```

**Fix:** Check that Blazor publish includes all necessary files:
```yaml
- task: DotNetCoreCLI@2
  inputs:
    command: 'publish'
    arguments: '--configuration Release --output $(Build.ArtifactStagingDirectory)/publish'
```

### **Issue: Static Web App Doesn't Exist**

**Symptoms:**
```
Error: Resource not found
```

**Fix:**
```powershell
# Verify Static Web App exists
az staticwebapp show `
  --name togosolidaritenewweb `
  --resource-group TogoSolidarity-RG
```

---

## 🔍 **Debugging Steps for Future Issues**

### **Step 1: Check Artifact Structure**

After the build stage completes:

1. Go to Azure DevOps → Pipeline run
2. Click on "1 published" artifact link
3. Download and inspect the `web-drop` artifact
4. Verify folder structure matches expectations

### **Step 2: Review Full Logs**

Scroll through the deployment logs looking for:
- ✅ "Uploading app content..."
- ✅ "App uploaded successfully"
- ❌ Any error messages before the final failure

### **Step 3: Test Locally**

Simulate the deployment locally:

```powershell
# Navigate to published output
cd "C:\Source\Repos\TogoSolidarity\bin\Release\net8.0\publish\TogoleseSolidarity.Web\wwwroot"

# Verify files exist
ls

# Should see: index.html, _framework/, etc.
```

---

## ✅ **Expected Success Output**

After fixing, you should see:

```
Deploy to Azure Static Web Apps
✅ Uploading app content to Azure Static Web Apps...
✅ App uploaded successfully
✅ Generating deployment package...
✅ Deploying to production environment...
✅ Deployment complete

Your site is live at:
https://agreeable-pond-0722d0d00.6.azurestaticapps.net
```

---

## 📊 **Alternative Approach: Simplify Artifact Structure**

If issues persist, modify the publish step to flatten the structure:

```yaml
- task: DotNetCoreCLI@2
  displayName: 'Publish Blazor WebAssembly'
  inputs:
    command: 'publish'
    publishWebProjects: false
    projects: '$(webProjectPath)'
    arguments: '--configuration $(buildConfiguration) --output $(Build.ArtifactStagingDirectory)/web'
    zipAfterPublish: false
    modifyOutputPath: false

- task: CmdLine@2
  displayName: 'Flatten wwwroot to artifact root'
  inputs:
    script: |
      mv $(Build.ArtifactStagingDirectory)/web/TogoleseSolidarity.Web/wwwroot/* $(Build.ArtifactStagingDirectory)/web-final/
      
- task: PublishBuildArtifacts@1
  displayName: 'Publish Web artifacts'
  inputs:
    PathtoPublish: '$(Build.ArtifactStagingDirectory)/web-final'
    ArtifactName: 'web-drop'
```

Then use:
```yaml
app_location: '$(System.ArtifactsDirectory)/web-drop'
```

---

## 📝 **Summary**

**Problem**: Deployment failed due to incorrect `app_location` path

**Root Cause**: Path didn't account for project folder name preservation

**Solution**: Updated path to include `TogoleseSolidarity.Web` folder

**Status**: Fixed and ready for re-deployment

---

**Next**: Commit the fix and re-run the pipeline!
