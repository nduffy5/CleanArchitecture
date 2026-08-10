# Database Connectivity Failure

**Applies to:** Web API, any service that uses `ApplicationDbContext`  
**Severity:** Critical — the application cannot serve requests that require data access.

---

## Symptoms

- Application startup fails with an exception such as:
  ```
  Npgsql.NpgsqlException: Failed to connect to <host>:<port>
  ```
- HTTP requests return `500 Internal Server Error` with a database-related error in the response body or logs.
- The `/health` endpoint returns `Unhealthy` or `Degraded` (the PostgreSQL health check probe fails).
- EF Core logs contain messages like `An error occurred while saving the entity changes` or `relation "TodoLists" does not exist`.
- Aspire dashboard shows the database resource in a red/error state.

---

## Diagnostic Steps

### 1. Check the Connection String

Verify that the `ConnectionStrings:CleanArchitectureDb` configuration value is set correctly for the running environment.

**Local / Aspire:**
```bash
# Inspect the environment variable injected by Aspire
dotnet run --project src/AppHost -- --print-env
```

**Kubernetes / container:**
```bash
kubectl get secret <app-secret> -o jsonpath='{.data.ConnectionStrings__CleanArchitectureDb}' | base64 -d
```

Expected format for PostgreSQL:
```
Host=<host>;Port=5432;Database=<db>;Username=<user>;Password=<password>
```

Common mistakes:
- Wrong hostname (e.g., `localhost` instead of the service DNS name in Kubernetes).
- Missing or incorrect `Port`.
- Password contains special characters that need URL-encoding.

### 2. Verify PostgreSQL Reachability

Confirm the PostgreSQL server is running and reachable from the application pod/container.

```bash
# From inside the application container
pg_isready -h <host> -p 5432 -U <user>

# Or using psql
psql "Host=<host>;Port=5432;Database=<db>;Username=<user>;Password=<password>" -c "SELECT 1;"
```

If `pg_isready` returns `no response`, the issue is network-level (firewall, DNS, service not running).

Check PostgreSQL pod health in Kubernetes:
```bash
kubectl get pods -l app=postgres
kubectl logs <postgres-pod>
```

### 3. Check EF Core Migration Status

If the database is reachable but queries fail with schema errors (e.g., `relation does not exist`), the database schema may be out of date.

```bash
# List applied migrations
dotnet ef migrations list \
  --project src/Infrastructure \
  --startup-project src/Web \
  --connection "<connection-string>"

# Check pending migrations
dotnet ef database update --dry-run \
  --project src/Infrastructure \
  --startup-project src/Web
```

If migrations are pending, apply them (see Remediation below).

### 4. Review Application Logs

```bash
# Kubernetes
kubectl logs deployment/<web-deployment> --since=5m | grep -i "database\|npgsql\|ef core\|migration"

# Docker Compose
docker compose logs web --since=5m | grep -i "database\|npgsql"
```

Look for:
- `An error occurred while initialising the database` — startup initialisation failed.
- `An error occurred while seeding the database` — seeding failed (see also [Seed Credential Rotation](seed-credential-rotation.md)).
- `Connection refused` / `timeout` — network issue.

---

## Remediation

### Connection String Is Wrong

1. Update the secret or environment variable with the correct connection string.
2. Restart the application pod/container to pick up the new value.

### PostgreSQL Is Down

1. Restart the PostgreSQL service/pod:
   ```bash
   kubectl rollout restart deployment/postgres
   ```
2. If using a managed service (Azure Database for PostgreSQL), check the Azure portal for service health.
3. Once PostgreSQL is healthy, the application will reconnect automatically on the next request (Npgsql uses connection pooling with automatic reconnect).

### Pending EF Core Migrations

Apply pending migrations against the target database:

```bash
dotnet ef database update \
  --project src/Infrastructure \
  --startup-project src/Web \
  --connection "<connection-string>"
```

> **Warning:** Run migrations during a maintenance window or use a blue/green deployment strategy to avoid downtime.

### Database Does Not Exist

```bash
dotnet ef database update \
  --project src/Infrastructure \
  --startup-project src/Web \
  --connection "<connection-string>"
```

This will create the database and apply all migrations from scratch.

---

## Prevention

- **Health checks:** The `/health` endpoint includes a PostgreSQL connectivity probe. Configure your orchestrator (Kubernetes liveness/readiness probes, Aspire health checks) to alert before the application starts serving traffic.
- **Migration automation:** Run `dotnet ef database update` as a Kubernetes init container or deployment pipeline step before rolling out a new application version.
- **Connection string validation at startup:** The application calls `EnsureCreatedAsync` / `MigrateAsync` during initialisation; startup will fail fast if the database is unreachable, preventing a partially-healthy deployment.
- **Secrets management:** Store connection strings in a secrets manager (Azure Key Vault, Kubernetes Secrets) rather than in `appsettings.json` to reduce misconfiguration risk.
