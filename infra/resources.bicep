targetScope = 'resourceGroup'

param location string
param apiAppName string = 'togosolidarityapi-${uniqueString(subscription().subscriptionId, resourceGroup().name)}'
param functionAppName string = 'togosolidarity-func-${uniqueString(subscription().subscriptionId, resourceGroup().name)}'
param storageAccountName string = 'togosolidarity${take(uniqueString(subscription().subscriptionId, resourceGroup().name), 10)}'
param sqlServerName string = 'togosolidarity-sql-${uniqueString(subscription().subscriptionId, resourceGroup().name)}'
param databaseName string = 'togosolidaritydb'
param sqlAdministratorLogin string
@secure()
param sqlAdministratorPassword string
@secure()
param signingKeySecret string
param jwtIssuer string
param jwtAudience string
param functionStorageName string = 'togofunc${take(uniqueString(resourceGroup().id), 12)}'
param createApiPlan bool = true
param createApiApp bool = true
param createSqlServer bool = true
param createSqlDatabase bool = true
param createSqlFirewallRule bool = true
param createApiConnectionString bool = true
param createBlazorStorage bool = true
param createFunctionStorage bool = true
param createFunctionPlan bool = true
param createFunctionApp bool = true

var appServicePlanName = 'togosolidarity-free-plan'
var functionPlanName = 'togosolidarity-functions-plan'

resource existingAppPlan 'Microsoft.Web/serverfarms@2024-04-01' existing = {
  name: appServicePlanName
}

resource appPlan 'Microsoft.Web/serverfarms@2024-04-01' = if (createApiPlan) {
  name: appServicePlanName
  location: location
  sku: {
    name: 'F1'
    tier: 'Free'
  }
  properties: {
    reserved: true
  }
}

resource existingApiApp 'Microsoft.Web/sites@2024-04-01' existing = {
  name: apiAppName
}

resource apiApp 'Microsoft.Web/sites@2024-04-01' = if (createApiApp) {
  name: apiAppName
  location: location
  kind: 'app,linux'
  properties: {
    serverFarmId: existingAppPlan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      alwaysOn: false
      ftpsState: 'Disabled'
      appSettings: [
        { 
          name: 'ASPNETCORE_ENVIRONMENT'
          value: 'Production'
        }
        {
          name: 'JwtOptions__SigningkeySecret'
          value: signingKeySecret
        }
        {
          name: 'JwtOptions__Issuer'
          value: jwtIssuer
        }
        {
          name: 'JwtOptions__Audience'
          value: jwtAudience
        }
      ]
    }
  }
  dependsOn: [appPlan]
}

resource existingSqlServer 'Microsoft.Sql/servers@2023-08-01' existing = {
  name: sqlServerName
}

resource sqlServer 'Microsoft.Sql/servers@2023-08-01' = if (createSqlServer) {
  name: sqlServerName
  location: location
  properties: {
    administratorLogin: sqlAdministratorLogin
    administratorLoginPassword: sqlAdministratorPassword
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
  }
}

resource sqlDatabase 'Microsoft.Sql/servers/databases@2023-08-01' = if (createSqlDatabase) {
  parent: existingSqlServer
  name: databaseName
  location: location
  sku: {
    name: 'Basic'
    tier: 'Basic'
  }
  properties: {
    collation: 'SQL_Latin1_General_CP1_CI_AS'
    maxSizeBytes: 2147483648
  }
  dependsOn: [sqlServer]
}

resource sqlFirewallAzure 'Microsoft.Sql/servers/firewallRules@2023-08-01' = if (createSqlFirewallRule) {
  parent: existingSqlServer
  name: 'AllowAzureServices'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
  dependsOn: [sqlServer]
}

var sqlConnectionString = 'Server=tcp:${sqlServerName}${environment().suffixes.sqlServerHostname},1433;Initial Catalog=${databaseName};Persist Security Info=False;User ID=${sqlAdministratorLogin};Password=${sqlAdministratorPassword};MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;'

resource apiConnectionString 'Microsoft.Web/sites/config@2024-04-01' = if (createApiConnectionString) {
  parent: existingApiApp
  name: 'connectionstrings'
  properties: {
    WebConnectionString: {
      value: sqlConnectionString
      type: 'SQLAzure'
    }
  }
  dependsOn: [apiApp]
}

resource blazorStorage 'Microsoft.Storage/storageAccounts@2023-05-01' = if (createBlazorStorage) {
  name: storageAccountName
  location: location
  sku: {
    name: 'Standard_LRS'
  }
  kind: 'StorageV2'
  properties: {
    allowBlobPublicAccess: true
    minimumTlsVersion: 'TLS1_2'
  }
}

resource existingBlazorStorage 'Microsoft.Storage/storageAccounts@2023-05-01' existing = {
  name: storageAccountName
}

resource existingFunctionStorage 'Microsoft.Storage/storageAccounts@2023-05-01' existing = {
  name: functionStorageName
}

resource functionStorage 'Microsoft.Storage/storageAccounts@2023-05-01' = if (createFunctionStorage) {
  name: functionStorageName
  location: location
  sku: {
    name: 'Standard_LRS'
  }
  kind: 'StorageV2'
  properties: {
    allowBlobPublicAccess: false
    minimumTlsVersion: 'TLS1_2'
  }
}

var functionStorageConnection = 'DefaultEndpointsProtocol=https;AccountName=${functionStorageName};EndpointSuffix=${az.environment().suffixes.storage};AccountKey=${existingFunctionStorage.listKeys().keys[0].value}'

resource existingFunctionPlan 'Microsoft.Web/serverfarms@2024-04-01' existing = {
  name: functionPlanName
}

resource functionPlan 'Microsoft.Web/serverfarms@2024-04-01' = if (createFunctionPlan) {
  name: functionPlanName
  location: location
  sku: {
    name: 'Y1'
    tier: 'Dynamic'
  }
  kind: 'functionapp'
  properties: {
    reserved: true
  }
}

resource functionApp 'Microsoft.Web/sites@2024-04-01' = if (createFunctionApp) {
  name: functionAppName
  location: location
  kind: 'functionapp,linux'
  properties: {
    serverFarmId: existingFunctionPlan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOTNET-ISOLATED|10.0'
      appSettings: [
        {
          name: 'AzureWebJobsStorage'
          value: functionStorageConnection
        }
        {
          name: 'FUNCTIONS_EXTENSION_VERSION'
          value: '~4'
        }
        {
          name: 'FUNCTIONS_WORKER_RUNTIME'
          value: 'dotnet-isolated'
        }
        {
          name: 'ASPNETCORE_ENVIRONMENT'
          value: 'Production'
        }
      ]
    }
  }
  dependsOn: [functionPlan, functionStorage]
}

output apiAppName string = apiAppName
output functionAppName string = functionAppName
output storageAccountName string = storageAccountName
output sqlServerName string = sqlServerName
output sqlDatabaseName string = databaseName
output functionStorageName string = functionStorageName
output apiHostname string = '${apiAppName}.azurewebsites.net'
output blazorWebsiteUrl string = createBlazorStorage ? blazorStorage!.properties.primaryEndpoints.web : existingBlazorStorage.properties.primaryEndpoints.web
output sqlConnectionString string = sqlConnectionString
