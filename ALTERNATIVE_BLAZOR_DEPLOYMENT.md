# Alternative Blazor Deployment - Using Azure CLI Instead

This approach uses Azure CLI to deploy directly, bypassing the AzureStaticWebApp@0 task which has been problematic.

## Update your azure-pipelines-web.yml deployment stage:

```yaml
- stage: DeployStaticWebApp
  displayName: '🚀 DEPLOY: Azure Static Web App'
  dependsOn: BuildBlazorWASM
  condition: succeeded()
  jobs:
  - job: DeployToAzure
    displayName: 'Deploy to togosolidaritenewweb'
    steps:
    - task: DownloadBuildArtifacts@1
      displayName: 'Download Web artifacts'
      inputs:
        buildType: 'current'
        downloadType: 'single'
        artifactName: 'web-drop'
        downloadPath: '$(System.ArtifactsDirectory)'

    # Debug: List everything
    - task: Bash@3
      displayName: 'Debug: Show all files'
      inputs:
        targetType: 'inline'
        script: |
          echo "=== System.ArtifactsDirectory ==="
          find $(System.ArtifactsDirectory) -type f | head -20
          echo ""
          echo "=== Checking web-drop ==="
          if [ -d "$(System.ArtifactsDirectory)/web-drop" ]; then
            echo "web-drop exists!"
            ls -la $(System.ArtifactsDirectory)/web-drop | head -10
          else
            echo "ERROR: web-drop directory not found!"
            echo "Available directories:"
            ls -la $(System.ArtifactsDirectory)
          fi

    # Alternative: Deploy using Azure CLI (more reliable)
    - task: AzureCLI@2
      displayName: 'Deploy using SWA CLI'
      inputs:
        azureSubscription: '$(azureSubscription)'
        scriptType: 'bash'
        scriptLocation: 'inlineScript'
        inlineScript: |
          # Install SWA CLI
          npm install -g @azure/static-web-apps-cli
          
          # Deploy using the token
          swa deploy \
            --app-location $(System.ArtifactsDirectory)/web-drop \
            --deployment-token $(AZURE_STATIC_WEB_APPS_API_TOKEN) \
            --env production
```

## Or even simpler - just verify the token first:

Run this PowerShell command to regenerate the token:

```powershell
az staticwebapp secrets list `
  --name togosolidaritenewweb `
  --resource-group TogoSolidarity-RG `
  --query "properties.apiKey" `
  --output tsv
```

Then update the pipeline variable with the NEW token.

Would you like me to help you try either of these approaches?
