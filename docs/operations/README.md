# Operations Runbooks

This directory contains operational runbooks for the Clean Architecture microservice solution. Each runbook follows a consistent structure: **Symptoms → Diagnostic Steps → Remediation → Prevention**.

Use these runbooks when responding to alerts, investigating incidents, or onboarding new operators.

## Runbook Index

| Runbook | Description |
|---|---|
| [Database Connectivity Failure](database-connectivity-failure.md) | Diagnose and resolve failures when the application cannot reach PostgreSQL |
| [Health Check Interpretation](health-check-interpretation.md) | Understand `/health` and `/alive` endpoints and act on failing responses |
| [TodoListService Unavailable](todolist-service-unavailable.md) | Handle scenarios where the monolith cannot reach TodoListService (HTTP 503, Polly retries, circuit breaker) |
| [Seed Credential Rotation](seed-credential-rotation.md) | Rotate the `Seed:AdminPassword` configuration value safely |

## Runbook Structure

Every runbook in this directory follows the same four-section layout:

1. **Symptoms** — Observable signals that indicate the problem (log messages, HTTP status codes, alerts).
2. **Diagnostic Steps** — Ordered steps to confirm the root cause.
3. **Remediation** — Actions to restore service.
4. **Prevention** — Changes that reduce the likelihood of recurrence.

## Related Documentation

- [Architecture Decision Records](../decisions/README.md) — Architectural context for the decisions that shaped this system.
