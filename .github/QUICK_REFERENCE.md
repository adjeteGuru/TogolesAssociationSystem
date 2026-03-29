# Quick Reference: GitHub Actions Workflows

## 🚀 Common Tasks

### Deploy to Production
```bash
# Push to main branch
git checkout main
git merge your-feature-branch
git push origin main
```
→ Triggers `build-and-deploy.yml` (full deployment)

### Deploy Only API
```bash
# Use manual dispatch
# Go to Actions → Deploy API to Azure → Run workflow
```
→ Choose Production or Staging

### Deploy Only Blazor WASM
```bash
# Use manual dispatch
# Go to Actions → Deploy Blazor WASM to Azure → Run workflow
```

### Test Changes (No Deployment)
```bash
# Push to any non-main branch
git checkout -b feature/my-feature
git push origin feature/my-feature
```
→ Triggers `dev-build.yml` (tests only, no artifacts)

### Clean Up Storage
```bash
# Use manual dispatch
# Go to Actions → Cleanup Old Artifacts → Run workflow
```
→ Deletes old artifacts immediately

## 🔍 Check Workflow Status

### View All Runs
```
Repository → Actions tab
```

### View Specific Workflow
```
Actions → Select workflow name from left sidebar
```

### Download Artifacts
```
Actions → Select run → Scroll to Artifacts section
```

## 📦 Artifact Naming Convention

| Workflow | Artifact Name | Contents |
|----------|--------------|----------|
| Main Pipeline | `api-app-{run-number}` | API published output |
| Main Pipeline | `blazor-wasm-{run-number}` | Blazor wwwroot |
| API Deploy | `api-release-{commit-sha}` | API published output |
| Blazor Deploy | `blazor-wasm-{commit-sha}` | Blazor wwwroot |

## ⚙️ Configuration Files

| File | Purpose |
|------|---------|
| `build-and-deploy.yml` | Main production pipeline |
| `deploy-api.yml` | Independent API deployment |
| `deploy-blazor.yml` | Independent Blazor deployment |
| `dev-build.yml` | Development/testing builds |
| `cleanup-artifacts.yml` | Storage cleanup automation |

## 🔐 Required Secrets

Add in **Settings → Secrets and variables → Actions**:

- `AZURE_CREDENTIALS`
- `AZURE_API_PUBLISH_PROFILE`
- `AZURE_STATIC_WEB_APPS_API_TOKEN`

## 💾 Storage Optimization Features

✅ 3-day artifact retention (vs 90 days default)
✅ Maximum compression (level 9)
✅ Debug symbols removed (`.pdb`)
✅ XML docs removed (`.xml`)
✅ Blazor: Only `wwwroot` uploaded
✅ Unique artifact names (no conflicts)
✅ Weekly automatic cleanup
✅ No artifacts on dev builds

## 📊 Estimated Storage Usage

| Scenario | Before | After | Savings |
|----------|--------|-------|---------|
| Single artifact | 500MB | 75MB | 85% |
| Retention period | 90 days | 3 days | 97% |
| Dev builds | Uploads | None | 100% |
| **Total** | **~45GB/month** | **~2GB/month** | **~95%** |

## 🛠️ Troubleshooting

### "Storage quota exceeded"
1. Run cleanup workflow manually
2. Wait 6-12 hours for recalculation
3. Check **Settings → Billing → Actions storage**

### Workflow not triggering
1. Check branch name matches workflow triggers
2. Verify file paths match workflow path filters
3. Check workflow permissions are enabled

### Deployment fails
1. Verify secrets are configured correctly
2. Check Azure resource names match workflow
3. Review Azure service logs

### Artifact not found
1. Check artifact retention hasn't expired (3 days)
2. Verify build job completed successfully
3. Check artifact name matches expected pattern

## 📞 Quick Links

- [GitHub Actions Docs](https://docs.github.com/en/actions)
- [Azure Web Apps Deploy](https://github.com/Azure/webapps-deploy)
- [Azure Static Web Apps](https://github.com/Azure/static-web-apps-deploy)
- [Upload Artifact Action](https://github.com/actions/upload-artifact)

---
**Last Updated:** 2025-01-15
