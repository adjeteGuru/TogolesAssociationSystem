# Azure DevOps Variable Group Configuration Guide

## Understanding Configuration Hierarchy

```
Runtime Configuration Priority (ASP.NET Core):
1. Azure App Service Configuration (HIGHEST - Overrides everything)
2. Environment Variables
3. appsettings.{Environment}.json
4. appsettings.json (LOWEST)
```

## ✅ CORRECT Setup:

### File Configuration (Source Code):
- **appsettings.json**: Default/development values (can have sensitive data for local dev)
- **appsettings.Production.json**: EMPTY or minimal values (checked into Git)
- **appsettings.Development.json**: Local development overrides (can have sensitive data, add to .gitignore if needed)

### Azure DevOps Variable Group:
Variables defined here are used in the pipeline to configure Azure App Service at deployment time.

## How to Set Up Your Variable Group in Azure DevOps:

### Step 1: Create/Edit Variable Group
1. Go to Azure DevOps → Your Project
2. Navigate to **Pipelines** → **Library**
3. Find or create Variable Group named: **Production**
4. Add the following variables:

### Step 2: Required Variables in "Production" Variable Group

The production pipeline deploys to existing resources and does not apply these provisioning variables or modify application settings. Configure application secrets separately in Azure App Service.

**Pipeline provisioning variable** | **Required value** | **Make Secret?**
--- | --- | ---
`SqlAdministratorLogin` | SQL administrator username | No
`SqlAdministratorPassword` | Strong password for the SQL administrator | ✅ YES
`JwtOptions__SigningkeySecret` | Base64-encoded JWT signing key | ✅ YES

The pipeline still references the `Production` variable group; authorize it in **Pipelines → Library → Production → Pipeline permissions**. Do not paste secret values into YAML or commit them to the repository.

Azure Pipelines jobs are non-interactive: the running pipeline cannot open a secure prompt for missing values. If provisioning stops, check the failed task's **Issues** and log output; it lists each missing variable or resource and the required next action. Add/fix the variable in the variable group (or fix its pipeline authorization), then rerun the pipeline.

### Resource provisioning behavior

- The pipeline uses only the explicitly named existing API, Function App, static storage account, SQL server and database. It validates them and verifies the API's configured SQL target before deployment and again immediately before deploying packages.
- If a resource is missing, the SQL target differs, or the service connection points to the wrong subscription, deployment stops. The pipeline does not create or recreate infrastructure.
- The pipeline does not explicitly rewrite API or Function App configuration, including database and storage connections. Deployment tasks may manage their own operational settings. Static website files and application packages are updated.
- Production SQL migrations are not run automatically. Review future schema changes and backups, and apply migrations separately to the verified original database before deploying code that requires them.
- Do **not** delete a resource group or database as a troubleshooting step. Deletion can permanently destroy data; restore from a verified backup requires a separate plan.

Commit the updated pipeline and validation script before running it. Do not retry an old run containing unsafe provisioning or discovery logic.

### Administrator-assisted password recovery

When a member cannot sign in, verify their identity out-of-band (for example by phone). An administrator can open that member's detail page and select **Issue temporary password**. The app generates a random password valid for 24 hours, stores only its password hash, revokes refresh sessions, and displays the credential once for immediate in-person/verbal handoff. Do not send it by email/text or paste it into logs or tickets. The member must enter it at login and set a new strong password before the app creates a normal session. This feature requires the `AdminTemporaryPasswordReset` migration to have been applied separately before use.

**Variable Name** | **Value Format** | **Make Secret?**
--- | --- | ---
`ApplicationInsightsConnectionString` | InstrumentationKey=...;IngestionEndpoint=... | No
`JwtOptions__SigningkeySecret` | Your Base64 encoded JWT secret | ✅ YES
`Stripe.PublishableKey` | pk_test_... or pk_live_... | No
`Stripe.SecretKey` | sk_test_... or sk_live_... | ✅ YES
`Stripe.WebhookSecret` | whsec_... | ✅ YES
`KeyVault.VaultUri` | https://togosolidarity-kv.vault.azure.net/ | No
`WebConnectionString` | Server=tcp:...;Database=...;Password=...; | ✅ YES

### Step 3: How to Add Variables

For each variable:
1. Click **+ Add**
2. Enter **Name** (exactly as shown above)
3. Enter **Value**
4. For sensitive values (passwords, keys, secrets):
   - Click the 🔒 **lock icon** to make it secret
   - This hides the value in logs and UI
5. Click **OK**

### Step 4: Variable Naming Convention

**In Variable Group:**
```
Stripe.PublishableKey    → Use dot notation
Stripe.SecretKey
KeyVault.VaultUri
```

**In Azure App Service (auto-converted by pipeline):**
```
Stripe__PublishableKey   → Becomes double underscore
Stripe__SecretKey
KeyVault__VaultUri
```

This is automatic - ASP.NET Core reads both formats correctly.

## Verification Steps

### After Pipeline Runs:

1. **Check Azure App Service Configuration:**
   ```powershell
   az webapp config appsettings list \
     --name togosolidariteapi \
     --resource-group TogoSolidarity-RG
   ```

2. **Verify in Azure Portal:**
   - Go to your App Service → **Configuration**
   - Check **Application settings** tab
   - You should see all variables from the pipeline

3. **Test Your API:**
   - Make a request to your API
   - Check if it can connect to the database
   - Verify JWT token generation works

## Common Issues & Solutions

### Issue 1: "Configuration value not found"
**Solution:** Check variable name spelling in Variable Group matches exactly what the pipeline expects.

### Issue 2: Pipeline can't access Variable Group
**Solution:** 
1. Go to Variable Group → **Pipeline permissions**
2. Grant access to your pipeline

### Issue 3: Values not updating in Azure
**Solution:** 
1. The `AzureAppServiceSettings` task must run successfully
2. Check pipeline logs for the "Configure Azure App Service Settings" step
3. Verify the task has permissions to modify App Service

## Security Best Practices

✅ **DO:**
- Keep `appsettings.Production.json` empty/minimal in source control
- Use Variable Groups with secret variables for sensitive data
- Use Azure Key Vault for highly sensitive secrets
- Rotate secrets regularly

❌ **DON'T:**
- Commit secrets to appsettings.Production.json
- Share secrets in chat, logs, or documentation
- Use development secrets in production

## Resource Group Name

**IMPORTANT:** Update the pipeline if your resource group name is different:
```yaml
resourceGroupName: 'TogoSolidarity-RG'  # ← Change this
```

Find your resource group name:
```powershell
az group list --query "[].name" -o table
```
