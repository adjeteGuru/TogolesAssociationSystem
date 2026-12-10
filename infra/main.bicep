targetScope = 'subscription'

@description('Azure region for the resource group and resources')
param location string = 'centralindia'

@description('Resource group name')
param resourceGroupName string = 'togosolidarity-rg'

@description('Unique suffix for globally named resources')
param uniqueSuffix string = uniqueString(subscription().subscriptionId, resourceGroupName)

@description('SQL administrator login')
param sqlAdministratorLogin string

@secure()
@description('SQL administrator password')
param sqlAdministratorPassword string

@secure()
@description('JWT signing key encoded as Base64')
param signingKeySecret string

@description('JWT issuer')
param jwtIssuer string = 'https://togolesolidarity.onmicrosoft.com/Togolese-Solidarity-API'

@description('JWT audience')
param jwtAudience string = '363da589-99ba-4069-944a-a8a3147ca765'

@description('API App Service name')
param apiAppName string = 'togosolidarityapi-${uniqueSuffix}'

@description('Function App name')
param functionAppName string = 'togosolidarity-func-${uniqueSuffix}'

@description('Blazor static hosting storage account name')
@minLength(3)
@maxLength(24)
param storageAccountName string = 'togosolidarity${take(uniqueSuffix, 10)}'

@description('SQL server name')
param sqlServerName string = 'togosolidarity-sql-${uniqueSuffix}'

@description('SQL database name')
param databaseName string = 'togosolidaritydb'

resource rg 'Microsoft.Resources/resourceGroups@2024-03-01' = {
  name: resourceGroupName
  location: location
}

module resources 'resources.bicep' = {
  name: 'togosolidarityResources'
  scope: rg
  params: {
    location: location
    apiAppName: apiAppName
    functionAppName: functionAppName
    storageAccountName: storageAccountName
    sqlServerName: sqlServerName
    databaseName: databaseName
    sqlAdministratorLogin: sqlAdministratorLogin
    sqlAdministratorPassword: sqlAdministratorPassword
    signingKeySecret: signingKeySecret
    jwtIssuer: jwtIssuer
    jwtAudience: jwtAudience
  }
}

output resourceGroupName string = rg.name
output apiAppName string = apiAppName
output apiHostname string = resources.outputs.apiHostname
output functionAppName string = functionAppName
output storageAccountName string = storageAccountName
output blazorWebsiteUrl string = resources.outputs.blazorWebsiteUrl
output sqlServerName string = sqlServerName
output sqlDatabaseName string = databaseName
output sqlConnectionString string = resources.outputs.sqlConnectionString
