# Health Check Interpretation

**Applies to:** All services that use `AddServiceDefaults` from `src/ServiceDefaults`  
**Severity:** Varies — a failing `/alive` check means the process is unresponsive; a failing `/health` check means a dependency is unhealthy.

---

## Overview

The application exposes two health check endpoints, both registered in `ServiceDefaults/Extensions.cs`:

| Endpoint | Purpose | Tags evaluated |
|---|---|---|
| `/health` | **Readiness** — all registered health checks must pass before the app accepts traffic | All checks |
| `/alive` | **Liveness** — only the `live`-tagged self-check must pass; confirms the process is running | `live` only |

Both endpoints return JSON with an overall `status` field (`Healthy`, `Degraded`, or `Unhealthy`) and a per-check breakdown.

> **Note:** In the default configuration these endpoints are only mapped in the `Development` environment. In production, enable them explicitly and protect them with network policies or authentication middleware.

---

## Symptoms

### `/alive` returns `Unhealthy`

- The process is running but the ASP.NET Core request pipeline is not responding.
- Kubernetes liveness probe fails → pod is restarted.
- Aspire dashboard shows the service in a red state.

### `/health` returns `Unhealthy` or `Degraded`

- One or more dependency checks (e.g., PostgreSQL, downstream HTTP services) have failed.
- The application may still be alive but cannot serve requests correctly.
- Kubernetes readiness probe fails → pod is removed from the load-balancer rotation.
- Clients receive `503 Service Unavailable` from the ingress/load balancer.

### No response from `/health` or `/alive`

- The process has crashed or is deadlocked.
- The port is not exposed or a firewall rule is blocking access.

---

## Diagnostic Steps

### 1. Query the Endpoints Directly

```bash
# Readiness check
curl -s http://<host>:<port>/health | jq .

# Liveness check
curl -s http://<host>:<port>/alive | jq .
```

A healthy response looks like:
```json
{
  "status": "Healthy",
  "results": {
    "self": { "status": "Healthy", "description": null }
  }
}
```

An unhealthy response includes the failing check name and description:
```json
{
  "status": "Unhealthy",
  "results": {
    "npgsql": { "status": "Unhealthy", "description": "Failed to connect to database" }
  }
}
```

### 2. Identify the Failing Check

Inspect the `results` object in the JSON response. Each key is a named health check. Common checks registered in this solution:

| Check name | What it tests |
|---|---|
| `self` | ASP.NET Core pipeline is alive (tagged `live`) |
| `npgsql` | PostgreSQL connectivity (added by `AddNpgsqlHealthCheck`) |

If the failing check is `npgsql`, follow the [Database Connectivity Failure](database-connectivity-failure.md) runbook.

### 3. Review Application Logs

```bash
kubectl logs deployment/<service> --since=5m | grep -i "health\|unhealthy\|degraded"
```

Health check failures are logged at `Warning` or `Error` level by the ASP.NET Core health check middleware.

### 4. Check Pod Restart Count

Repeated liveness probe failures cause Kubernetes to restart the pod:

```bash
kubectl get pods
# Look for a high RESTARTS count

kubectl describe pod <pod-name>
# Look for "Liveness probe failed" events
```

### 5. Investigate Process-Level Issues

If `/alive` is failing but the pod is running:

```bash
# Check CPU/memory pressure
kubectl top pod <pod-name>

# Check for thread-pool starvation in logs
kubectl logs <pod-name> | grep -i "thread\|timeout\|deadlock"
```

---

## Remediation

### Failing `self` (liveness) check

1. Restart the pod: `kubectl rollout restart deployment/<service>`
2. If restarts are frequent, investigate memory leaks or CPU starvation (see Prevention).

### Failing dependency check (e.g., `npgsql`)

1. Diagnose and fix the underlying dependency (see [Database Connectivity Failure](database-connectivity-failure.md)).
2. The health check will automatically recover once the dependency is healthy — no restart required.

### Health endpoints not responding at all

1. Verify the service is running: `kubectl get pods`
2. Check that the port is correctly exposed: `kubectl get svc`
3. Confirm `MapDefaultEndpoints()` is called in `Program.cs` and the environment is `Development` (or the production guard has been removed).

---

## Prevention

- **Kubernetes probes:** Configure `livenessProbe` on `/alive` and `readinessProbe` on `/health` with appropriate `initialDelaySeconds` to avoid false failures during startup.
- **Alerting:** Set up alerts on health check status changes via your observability platform (OpenTelemetry metrics include health check state).
- **Dependency health checks:** Register a health check for every critical dependency (database, downstream services) so failures are surfaced immediately.
- **Production exposure:** Before enabling health endpoints in production, restrict access to internal networks or use a dedicated management port.
