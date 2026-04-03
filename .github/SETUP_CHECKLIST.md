# Workflow Setup Checklist

Use this checklist to ensure your GitHub Actions workflows are properly configured.

## ☐ Step 1: Review Workflow Files

- [ ] Read `.github/workflows/README.md`
- [ ] Review `.github/WORKFLOWS_SETUP_COMPLETE.md`
- [ ] Understand each workflow's purpose
- [ ] Review `.github/QUICK_REFERENCE.md`

## ☐ Step 2: Configure GitHub Secrets

Go to **Repository Settings** → **Secrets and variables** → **Actions**

### API Deployment Secrets
- [ ] `AZURE_CREDENTIALS` - Azure service principal (JSON)
  ```json
  {
    "clientId": "<GUID>",
    "clientSecret": "<secret>",
    "subscriptionId": "<GUID>",
    "tenantId": "<GUID>"
  }
  ```
- [ ] `AZURE_API_PUBLISH_PROFILE` - Download from Azure App Service

### Blazor Deployment Secrets
- [ ] `AZURE_STATIC_WEB_APPS_API_TOKEN` - Get from Static Web Apps in Azure Portal

## ☐ Step 3: Update Workflow Configuration

### build-and-deploy.yml
- [ ] Line 7: Verify branch names (`main`, `DecomissionAutoMapper`)
- [ ] Line 87: Update Blazor Static Web Apps URL
- [ ] Line 106: Verify API app name (`togolesesolidarityapi`)

### deploy-api.yml
- [ ] Line 20-24: Verify API project paths
- [ ] Line 38: Verify test project path exists
- [ ] Line 39: Update Azure API app name if different
- [ ] Line 78: Verify Azure App Service name

### deploy-blazor.yml
- [ ] Line 8: Verify branch name (`main`)
- [ ] Line 14: Verify Blazor project path
- [ ] Line 51: Update Static Web Apps URL

## ☐ Step 4: Set Workflow Permissions

Go to **Repository Settings** → **Actions** → **General**

- [ ] Under "Workflow permissions", select **Read and write permissions**
- [ ] Check **Allow GitHub Actions to create and approve pull requests**
- [ ] Save changes

## ☐ Step 5: Create GitHub Environments (Optional but Recommended)

Go to **Repository Settings** → **Environments**

### Create Production-API Environment
- [ ] Click **New environment**
- [ ] Name: `Production-API`
- [ ] Add protection rules (optional):
  - [ ] Required reviewers
  - [ ] Wait timer
  - [ ] Deployment branches: `main` only

### Create Production-Web Environment
- [ ] Click **New environment**
- [ ] Name: `Production-Web`
- [ ] Add protection rules (optional)

## ☐ Step 6: Verify Azure Resources

### Azure App Service (API)
- [ ] App Service exists: `togolesesolidarityapi`
- [ ] Correct region: `centralindia-01`
- [ ] .NET 8 runtime configured
- [ ] App Service plan has sufficient resources

### Azure Static Web Apps (Blazor)
- [ ] Static Web App exists
- [ ] API token is valid
- [ ] Custom domain configured (if applicable)

## ☐ Step 7: Test Workflows

### Test Development Build (No Deployment)
```bash
git checkout -b test/workflow-setup
git add .github/
git commit -m "Add optimized GitHub Actions workflows"
git push origin test/workflow-setup
```
- [ ] Workflow `dev-build.yml` triggers
- [ ] Build succeeds
- [ ] Tests pass
- [ ] No artifacts uploaded
- [ ] Code coverage appears (if tests exist)

### Test Production Deployment (Full)
```bash
git checkout main
git merge test/workflow-setup
git push origin main
```
- [ ] Workflow `build-and-deploy.yml` triggers
- [ ] Build job completes successfully
- [ ] Artifacts are created with correct names
- [ ] Deploy-API job runs (if on main branch)
- [ ] Deploy-Web job runs (if on main branch)
- [ ] API deploys to Azure App Service
- [ ] Blazor deploys to Static Web Apps

## ☐ Step 8: Verify Deployments

### API Verification
- [ ] Visit: `https://togolesesolidarityapi-dxanh3ckcwfxfeds.centralindia-01.azurewebsites.net/swagger`
- [ ] Swagger UI loads
- [ ] API endpoints respond

### Blazor WASM Verification
- [ ] Visit: Your Static Web Apps URL
- [ ] Application loads
- [ ] Can authenticate
- [ ] API calls work

## ☐ Step 9: Monitor Storage

### Check Artifact Storage
- [ ] Go to **Settings** → **Billing and plans** → **Plans and usage**
- [ ] Note current storage usage
- [ ] Monitor over next few days
- [ ] Verify usage stays within quota

### Review Artifacts
- [ ] Go to **Actions** → Select a workflow run
- [ ] Check artifact sizes
- [ ] Verify artifacts expire after 3 days
- [ ] Confirm artifact names follow pattern

## ☐ Step 10: Schedule Cleanup (Optional)

### Manual Cleanup Test
- [ ] Go to **Actions** → **Cleanup Old Artifacts**
- [ ] Click **Run workflow**
- [ ] Leave defaults (7 days, keep 5 recent)
- [ ] Run workflow
- [ ] Verify old artifacts are deleted

### Verify Weekly Schedule
- [ ] Cleanup workflow is scheduled for Sundays
- [ ] Workflow has correct permissions
- [ ] First automatic run completes successfully

## ☐ Step 11: Documentation

- [ ] Update project README with CI/CD information
- [ ] Document deployment process for team
- [ ] Share `.github/QUICK_REFERENCE.md` with team
- [ ] Create runbook for common issues

## ☐ Step 12: Optional Enhancements

### Code Coverage Badge (Optional)
- [ ] Add Codecov or Coveralls integration
- [ ] Add coverage badge to README

### Status Badges (Optional)
Add to your README.md:
```markdown
![Build Status](https://github.com/adjeteGuru/TogolesAssociationSystem/workflows/Build%20and%20Deploy%20Togolese%20Solidarity/badge.svg)
![API Deploy](https://github.com/adjeteGuru/TogolesAssociationSystem/workflows/Deploy%20API%20to%20Azure/badge.svg)
```

### Slack/Teams Notifications (Optional)
- [ ] Add notification action to workflows
- [ ] Configure webhook URL
- [ ] Test notifications

### Branch Protection (Recommended)
- [ ] Go to **Settings** → **Branches**
- [ ] Add rule for `main` branch
- [ ] Require status checks to pass
- [ ] Require pull request reviews
- [ ] Include administrators

## ✅ Completion Checklist

- [ ] All secrets configured
- [ ] All workflows tested successfully
- [ ] Deployments verified working
- [ ] Storage usage within limits
- [ ] Team documentation updated
- [ ] Cleanup workflow tested

## 📋 Maintenance Schedule

### Daily
- [ ] Monitor workflow failures in Actions tab

### Weekly
- [ ] Review artifact storage usage
- [ ] Check cleanup workflow ran successfully

### Monthly
- [ ] Review and rotate Azure credentials
- [ ] Update workflow dependencies (actions versions)
- [ ] Review deployment logs for issues

---

**Setup Date:** _________________
**Completed By:** _________________
**Notes:**
