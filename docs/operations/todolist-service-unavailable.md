# TodoListService Unavailable

**Applies to:** Monolith Web API when calling the extracted `TodoListService` microservice  
**Severity:** High — all TodoList-related operations in the monolith will fail until the service recovers.

---

## Background

As part of the microservice extraction, `TodoListService` was split out of the monolith. The monolith communicates with it over HTTP using a typed `HttpClient`. The client is configured with **Polly** resilience policies (via `AddStandardResilienceHandler` in `ServiceDefaults`) to handle transient failures gracefully.

When `TodoListService` is unreachable and all retry attempts are exhausted, the monolith returns **HTTP 503 Service Unavailable** to the calling client.

---

## Symptoms

- API requests to TodoList endpoints (e.g., `GET /api/TodoLists`, `POST /api/TodoLists`) return **HTTP 503 Service Unavailable**.
- Application logs contain messages such as:
  ```
  The request was canceled due to the configured HttpClient.Timeout of 30 seconds elapsing.
  Polly: Retry attempt 3 of 3 failed.
  ```
- The Aspire dashboard shows `TodoListService` in a red/error state or the service is missing from the service list.
- Kubernetes readiness probe for `TodoListService` is failing, causing it to be removed from the load-balancer rotation.
- If the circuit breaker has opened, logs will contain:
  ```
  Polly: Circuit breaker is open. Calls are not allowed.
  ```

---

## Diagnostic Steps

### 1. Confirm TodoListService Is Unreachable

```bash
# From inside the monolith container, attempt to reach TodoListService
curl -s http://todolist-service/health

# Or using service discovery name
curl -s http://TodoListService/health
```

If this returns a connection error or times out, the service is down or the network path is broken.

### 2. Check TodoListService Pod Status

```bash
kubectl get pods -l app=todolist-service
kubectl describe pod <todolist-service-pod>
kubectl logs <todolist-service-pod> --since=10m
```

Look for:
- `CrashLoopBackOff` — the service is crashing on startup (check logs for the root cause).
- `OOMKilled` — the pod ran out of memory.
- `Pending` — the pod cannot be scheduled (resource constraints).

### 3. Inspect Polly Retry Behavior in Monolith Logs

```bash
kubectl logs deployment/<monolith> --since=5m | grep -i "polly\|retry\|circuit"
```

The standard resilience handler configured by `AddStandardResilienceHandler()` applies:

| Policy | Default behavior |
|---|---|
| **Retry** | 3 retries with exponential back-off (≈ 2 s, 4 s, 8 s) |
| **Circuit breaker** | Opens after a configurable failure threshold; half-opens after a break duration |
| **Timeout** | Per-attempt and total request timeout |

If the circuit breaker is open, the monolith will fail fast (immediately return 503) without attempting to call `TodoListService` until the break duration elapses.

### 4. Check Network Policies and Service Discovery

```bash
# Verify the Kubernetes Service exists
kubectl get svc todolist-service

# Verify DNS resolution from the monolith pod
kubectl exec -it <monolith-pod> -- nslookup todolist-service
```

### 5. Review TodoListService Health Check

```bash
curl -s http://todolist-service/health | jq .
curl -s http://todolist-service/alive | jq .
```

A failing `/health` response will indicate which dependency (e.g., its own database) is unhealthy.

---

## Remediation

### TodoListService Pod Is Crashing

1. Identify the crash reason from pod logs:
   ```bash
   kubectl logs <todolist-service-pod> --previous
   ```
2. Fix the root cause (e.g., missing environment variable, database connectivity — see [Database Connectivity Failure](database-connectivity-failure.md)).
3. Restart the deployment:
   ```bash
   kubectl rollout restart deployment/todolist-service
   ```

### Circuit Breaker Is Open

The Polly circuit breaker will automatically transition to **half-open** after the configured break duration (default: 30 seconds) and allow a probe request through. If the probe succeeds, the circuit closes and normal traffic resumes.

To force an immediate recovery after fixing the underlying issue:
1. Restart the monolith pod to reset the in-memory circuit breaker state:
   ```bash
   kubectl rollout restart deployment/<monolith>
   ```

> **Note:** Restarting the monolith is only necessary if you need to recover faster than the break duration allows. In most cases, waiting for the automatic half-open transition is preferable.

### TodoListService Is Healthy but Monolith Still Returns 503

1. Verify service discovery is resolving correctly (Step 4 above).
2. Check that the `HttpClient` base address is configured correctly in the monolith's `appsettings.json` or environment variables.
3. Confirm the Polly retry policy has not been misconfigured with a very long break duration.

---

## Prevention

- **Health checks:** Register a health check in the monolith that probes `TodoListService /alive`. This surfaces the dependency failure in the monolith's own `/health` endpoint.
- **Circuit breaker tuning:** Review the Polly circuit breaker thresholds. A break duration that is too long will keep the circuit open even after `TodoListService` recovers.
- **Graceful degradation:** Where possible, implement fallback behavior in the monolith (e.g., return cached data or a reduced response) when `TodoListService` is unavailable, rather than propagating a 503 to the end user.
- **Observability:** Add OpenTelemetry metrics for Polly policy events (retry count, circuit state) to detect degraded connectivity before it becomes a full outage.
- **Pod disruption budgets:** Configure a `PodDisruptionBudget` for `TodoListService` to prevent all replicas from being taken down simultaneously during node maintenance.
