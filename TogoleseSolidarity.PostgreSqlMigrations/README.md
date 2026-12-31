# Initial PostgreSQL migration for Fly.io

The `InitialPostgreSql` migration creates the schema for a **new, empty
PostgreSQL database** from the GitHub version of the application. It includes
next-of-kin sharing, contribution history, and event campaigns. Event campaigns
start disabled. It creates no sample members, passwords, or administrator
accounts and does not import data from SQL Server.

Use the GitHub `master` branch once this migration is merged. The separate
`PostgreSqlAppDbContext`, migration project, and `__EFPostgreSqlMigrationsHistory`
table keep it separate from the Azure SQL Server migrations. Do not run
`migrations add` to initialize a database; the initial migration is already
checked in.

## 1. Review the SQL without connecting to a database

From the GitHub checkout root, with the .NET 10 SDK and `dotnet-ef` installed,
run the following in a fresh PowerShell session. This preview uses a
placeholder connection:

```powershell
$project = '.\TogoleseSolidarity.PostgreSqlMigrations\TogoleseSolidarity.PostgreSqlMigrations.csproj'
$env:Database__Provider = 'PostgreSQL'
$env:ConnectionStrings__PostgreSqlConnectionString = 'Host=127.0.0.1;Port=1;Database=design_only;Username=unused'
$sql = Join-Path ([System.IO.Path]::GetTempPath()) 'togosolidarity-initial-postgresql.sql'

try {
    dotnet ef migrations script --idempotent --project $project --startup-project $project --context PostgreSqlAppDbContext --output $sql
    if ($LASTEXITCODE -ne 0) { throw 'Could not generate the PostgreSQL migration script.' }
    Write-Output $sql
} finally {
    Remove-Item Env:\ConnectionStrings__PostgreSqlConnectionString
    Remove-Item Env:\Database__Provider
}
```

Inspect the script before applying it. It should create the PostgreSQL tables,
foreign keys, and migration history, and seed only the feature settings.

## 2. Apply it when the database is ready

Provision a dedicated empty PostgreSQL database for the intended Fly environment.
Verify the host, port, database name, TLS settings, and permissions with the
provider. Use a direct database connection or the provider's recommended
migration endpoint. If the connection is only reachable on Fly's private
network, run from a machine with authorized access or use an authorized proxy.
The migration does not provision infrastructure and is not run by the Fly workflow.

Use an Npgsql connection string (not a `postgres://` URL), for example
`Host=db.example.org;Port=5432;Database=togosolidarity;Username=migrator;Password=...;SSL Mode=VerifyFull`.
Use the provider's certificate settings. Enter the actual value at the masked
prompt, not in this file, shell history, or source control. The commands below
reuse `$project` from step 1:

```powershell
$env:Database__Provider = 'PostgreSQL'
$conn = Read-Host 'PostgreSQL migration connection string' -AsSecureString
$env:ConnectionStrings__PostgreSqlConnectionString = [pscredential]::new('migration', $conn).GetNetworkCredential().Password
try {
    dotnet ef database update --project $project --startup-project $project --context PostgreSqlAppDbContext
    if ($LASTEXITCODE -ne 0) { throw 'PostgreSQL migration failed. Review the error before continuing.' }
    dotnet ef migrations list --project $project --startup-project $project --context PostgreSqlAppDbContext
    if ($LASTEXITCODE -ne 0) { throw 'Could not verify the PostgreSQL migration.' }
} finally {
    Remove-Item Env:\ConnectionStrings__PostgreSqlConnectionString
    Remove-Item Env:\Database__Provider
    Remove-Variable conn
}
```

Verify that `InitialPostgreSql` is listed as applied, not pending. Running
`database update` again at the same revision should report no new migrations.
Do not use the initial migration as a way to adopt an existing database or
overwrite its schema. Clean up the preview SQL file when you no longer need it.

## Before deploying the API

This migration prepares the schema only. The Fly API still blocks
`Database__Provider=PostgreSQL`; provider registration and real-server
application tests are a separate step. Rehearse on an isolated PostgreSQL server
before pointing Fly at the database. Verify reads and writes, authentication,
calendar and UTC timestamp handling, and concurrent administrator changes.
Set up the first administrator through a separately reviewed process; the
migration intentionally does not create one.
