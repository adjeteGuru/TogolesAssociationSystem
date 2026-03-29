# GitHub Actions Workflows

This directory contains CI/CD workflows for the Togolese Solidarity Association System.

## Workflows

### 1. `build-and-deploy.yml` - Main CI/CD Pipeline
**Triggers:**
- Push to `main` or `DecomissionAutoMapper` branches
- Pull requests to `main`
- Manual dispatch

**Jobs:**
- **Build**: Compiles, tests, and publishes both API and Blazor WASM
- **Deploy-API**: Deploys API to Azure App Service (production only)
- **Deploy-Web**: Deploys Blazor WASM to Azure Static Web Apps (production only)

**Optimizations:**
- Removes `.pdb` and `.xml` files to reduce artifact size
- Only uploads `wwwroot` for Blazor WASM
- 3-day artifact retention
- Maximum compression (level 9)
- Unique artifact names with run number

### 2. `deploy-api.yml` - API Deployment
**Triggers:**
- Push to `main` with changes to API-related projects
- Manual dispatch with environment selection (Production/Staging)

**Features:**
- Builds and tests API independently
- Supports staging and production environments
- Azure login/logout for security

### 3. `deploy-blazor.yml` - Blazor WASM Deployment
**Triggers:**
- Push to `main` with changes to Web-related projects
- Manual dispatch

**Features:**
- Builds Blazor WASM independently
- Deploys to Azure Static Web Apps
- Only uploads necessary `wwwroot` folder

### 4. `dev-build.yml` - Development Build
**Triggers:**
- Push to any branch except `main`
- Pull requests to any branch except `main`

**Features:**
- Fast feedback for development branches
- Test result publishing
- Code coverage reports
- PR comments with coverage summary
- No artifact uploads (saves storage)

### 5. `cleanup-artifacts.yml` - Artifact Cleanup
**Triggers:**
- Weekly schedule (Sunday midnight UTC)
- Manual dispatch

**Features:**
- Deletes artifacts older than 7 days (configurable)
- Keeps 5 most recent artifacts (configurable)
- Helps manage GitHub Actions storage quota

## Required Secrets

Configure these secrets in your GitHub repository settings:

### API Deployment
- `AZURE_CREDENTIALS` - Azure service principal credentials (JSON)
- `AZURE_API_PUBLISH_PROFILE` - Azure App Service publish profile

### Blazor WASM Deployment
- `AZURE_STATIC_WEB_APPS_API_TOKEN` - Static Web Apps deployment token

## Storage Optimization

These workflows implement several optimizations to avoid hitting GitHub's artifact storage quota:

1. **Short retention**: Artifacts are kept for only 3 days
2. **Size reduction**: Debug symbols and XML docs are removed
3. **Selective uploads**: Only necessary files are uploaded (e.g., `wwwroot` for Blazor)
4. **Maximum compression**: Level 9 compression for all artifacts
5. **Automatic cleanup**: Weekly cleanup of old artifacts
6. **Unique names**: Artifacts named with run number or SHA to avoid conflicts

## Storage Limits

- **GitHub Free**: 500 MB
- **GitHub Pro**: 1 GB
- **GitHub Team/Enterprise**: 2 GB

## Manual Artifact Cleanup

To manually clean up artifacts:
1. Go to **Actions** → **Cleanup Old Artifacts**
2. Click **Run workflow**
3. Optionally adjust age and skip_recent parameters

## Monitoring Storage

Check your storage usage:
1. Go to **Settings** → **Billing and plans**
2. View **Actions** storage usage

## Environment Configuration

### Production Environment
Update these URLs in the workflow files to match your Azure resources:
- API: `togolesesolidarityapi-dxanh3ckcwfxfeds.centralindia-01.azurewebsites.net`
- Web: Update the Static Web Apps URL in `deploy-blazor.yml`

## Troubleshooting

### Artifact Storage Quota Error
If you see "Artifact storage quota has been hit":
1. Run the cleanup workflow manually
2. Wait 6-12 hours for quota recalculation
3. Check storage usage in billing settings
4. Consider reducing retention days further (e.g., 1 day)

### Build Failures
- Check test results in the workflow run
- Review build logs for compilation errors
- Ensure all project references are correct

### Deployment Failures
- Verify Azure credentials are valid
- Check that Azure resources exist
- Review Azure App Service logs
