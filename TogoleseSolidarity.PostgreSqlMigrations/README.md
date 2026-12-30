# PostgreSQL trial: incomplete, do not deploy

This separate project and `PostgreSqlAppDbContext` isolate PostgreSQL migration
discovery and the `__EFPostgreSqlMigrationsHistory` table from SQL Server.
There is **no checked-in PostgreSQL migration or snapshot yet**. The API
deliberately rejects `Database__Provider=PostgreSQL` until those are generated,
reviewed, and validated. SQL Server remains the default.

Only use a newly provisioned, empty, dedicated trial database. No existing data
should be copied or removed. Separate history tables and contexts do not prevent
a user from explicitly configuring the wrong PostgreSQL database; independently
verify the server, database, and credentials before executing any database command.
The provider requires an Npgsql connection string in
`ConnectionStrings__PostgreSqlConnectionString`; URL-form connection strings
are not supported by this factory.

Next steps: generate the initial migration and model snapshot for
`PostgreSqlAppDbContext` into this project, review the entire schema and all
three seed rows, generate and inspect the SQL script, and apply it manually only
to the confirmed new empty trial database. Test migration reapplication,
foreign keys, timestamp and date queries, writes and reads, authentication and
the concurrent administrator guard against real PostgreSQL. Only then add the
API project reference and provider registration; do not enable automatic
production migrations or `EnsureCreated`.

Calendar fields, including event celebration dates, preserve their wall-clock values as timestamp without time zone;
security and token timestamps use UTC timestamp with time zone. Application
inputs with offsets and cross-field date comparisons require real-server testing.
The PostgreSQL administrator guard uses a transaction-scoped advisory lock under
READ COMMITTED; test concurrent administration flows before relying on it.

The privacy, deceased-member and optional event-campaign changes are present in
the application model. Their SQL Server migrations must not be used for PostgreSQL.
The initial PostgreSQL migration must include and validate these changes before
PostgreSQL support can be enabled.