# Fly.io API trial (isolated; not production)

This is a deployment template, not a verified working deployment. It deploys only the API; the frontend must be configured and hosted separately. Do not use production apps, data, credentials, signing keys, or databases. No Fly resource has been created or changed by adding these files.

## Preconditions and safety

1. Review the isolated source and all five new deployment files before committing or pushing them to a separate trial repository/branch. The Docker context is deny-by-default: it includes only explicitly listed C# source directories and project files, not appsettings, local settings, certificates, the Git directory, or build outputs. Update the allowlist if source directories or build inputs change. Review allowed source files too: an allowlist cannot detect credentials embedded in code.
2. Separately create an isolated Fly app and any networking needed for it, with a trial-only Fly organization/token and data. Deployment requires an **existing app** and the workflow never runs `fly launch` or creates an app. Deploy can still create/update Machines, release an image, and incur charges. It uses `--no-public-ips`; arrange any needed public IPs separately or it will not be publicly reachable. It uses `--ha=false` to avoid automatically adding a spare Machine. Review the template region and VM size; an existing app's Machines may be reconfigured by deploy.
3. Configure GitHub's `fly-trial` environment **before** enabling the workflow: restrict permitted branches, require reviewers where available, and store an app-scoped deploy token as its `FLY_API_TOKEN` environment secret. GitHub protection capabilities depend on repository visibility and plan; verify they actually apply. Limit who can dispatch workflows or modify the branch, workflow, and environment. The workflow passes the input safely as an environment variable, validates it, and overrides the template app name with `--app`. A syntactically valid name is not proof it is a trial app: reviewers must verify the target and token scope. Never print tokens or put them in the repository, workflow input, Docker build args, logs, or command-line history.
4. Workflow dispatch is manual only. GitHub requires the workflow to exist on the default branch for manual dispatch; select a reviewed trial ref when dispatching, enter the exact existing trial app name, and approve the protected environment. The job builds the API, runs the API unit and integration test projects, builds an image, and only then deploys. Failures block deploy. `flyctl deploy --local-only` builds again using the local Docker daemon; it does not deploy the separately tagged CI image. No automatic release command is run (`--skip-release-command`), and this workflow performs no database migrations.

## Runtime configuration

The image intentionally contains no appsettings files. Set sensitive values as Fly app secrets using Fly's secure secret-management mechanisms; do not paste them into tracked files or disclose them in CI output. ASP.NET Core maps double underscores to configuration separators.

| Variable | Purpose |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | `Production`, set in the template. Do not use Development: application startup applies relational migrations in Development. |
| `ASPNETCORE_URLS` | `http://0.0.0.0:8080`, set in the template; Fly terminates HTTPS. |
| `ConnectionStrings__WebConnectionString` | Trial-only SQL Server connection string, stored as a Fly secret. The Production API currently uses SQL Server. |
| `JwtOptions__SigningkeySecret` | Trial-only base64-encoded signing key, stored as a Fly secret. Use sufficiently strong random key material. |
| `JwtOptions__Issuer`, `JwtOptions__Audience` | Consistent trial-only JWT issuer and audience; configure for token issuance and validation. |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | Optional Azure Monitor exporter connection; leave unset unless intentionally using a trial telemetry resource. |

Provision any isolated database schema through a separately reviewed process; this configuration neither provisions nor migrates it. The current API explicitly uses EF Core SQL Server and SQL Server migrations. **PostgreSQL is not supported by this configuration:** a PostgreSQL trial requires separately implementing and testing a compatible provider, configuration, schema/migrations, and data conversion; merely supplying a PostgreSQL connection string will not work. Ensure network reachability, encryption, access controls, and backups for the selected trial database.

For the separately hosted frontend, public community branding and the community API
address are configured through the frontend appsettings files. The existing public
`api-config.json` may override the Togo API address; for a custom community any
override must match its configured API address. Configure `Cors__AllowedOrigins__0`
on the API for the frontend origin. These values are not secrets. Privacy notices
remain drafts requiring review by each organisation.

## Operational limitations

- The HTTP service listens on port 8080 and is configured to stop when idle and start on demand, with zero minimum running Machines. Cold starts and request latency are expected. Background token cleanup does not run while stopped; do not rely on it for timely cleanup. Fly may keep Machines running based on traffic or capacity; zero is not guaranteed.
- Scale-to-zero is **not free hosting**: Machines while running, IPs, database, storage, network egress, and other services may be billed, even when the API is idle. Check current Fly pricing, account requirements, payment method, usage and budgets before creating resources. Trial resources must be removed separately after use.
- There is no configured application health endpoint/check. Startup, authentication, database access, HTTPS/forwarded-header behavior, rate limiting, and cold starts require end-to-end testing. Existing production CORS origins and frontend API URLs are not configured for this trial; handle them separately. Do not route real users or production traffic here.
- API build and both selected test projects must pass on the target runner; Docker build, runtime, Fly authentication, deployment, networking, costs, and full application behavior have not been verified by this template. A successful deployment alone does not establish readiness.