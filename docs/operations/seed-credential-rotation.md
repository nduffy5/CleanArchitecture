# Seed Credential Rotation

**Applies to:** Web API — the `ApplicationDbContextInitialiser` seeding process  
**Severity:** Medium — stale or compromised seed credentials allow unauthorized access to the administrator account.

---

## Background

During database initialisation, `ApplicationDbContextInitialiser.TrySeedAsync()` creates a default administrator user with the username `administrator@localhost`. The password for this account is currently hardcoded in the seeding code as `Administrator1!`.

The `Seed:AdminPassword` configuration key is the intended mechanism for supplying this password via environment-specific configuration rather than hardcoding it, allowing the credential to be rotated without a code change.

---

## Symptoms

- A security audit or penetration test identifies that the default administrator password (`Administrator1!`) is still in use.
- The administrator account has been compromised and the password must be changed immediately.
- A compliance requirement mandates periodic credential rotation.
- Deployment pipelines report that the `Seed:AdminPassword` secret is expired or has been revoked.

---

## Diagnostic Steps

### 1. Confirm the Current Password Source

Check whether `Seed:AdminPassword` is already being read from configuration:

```bash
# In the running container
kubectl exec -it <web-pod> -- printenv | grep -i seed

# Or inspect the secret
kubectl get secret <app-secret> -o jsonpath='{.data.Seed__AdminPassword}' | base64 -d
```

If the environment variable is not set, the application is using the hardcoded fallback value.

### 2. Verify the Administrator Account Exists

Connect to the database and check the ASP.NET Core Identity `AspNetUsers` table:

```sql
SELECT "UserName", "PasswordHash"
FROM "AspNetUsers"
WHERE "UserName" = 'administrator@localhost';
```

If the row exists, the account was seeded. The `PasswordHash` column will contain a bcrypt hash — you cannot reverse it, but you can reset it (see Remediation).

### 3. Check Application Logs for Seeding Errors

```bash
kubectl logs deployment/<web-deployment> --since=1h | grep -i "seed\|administrator\|identity"
```

Look for:
- `An error occurred while seeding the database` — seeding failed, possibly because the password does not meet ASP.NET Core Identity's complexity requirements.
- `PasswordTooShort`, `PasswordRequiresNonAlphanumeric`, etc. — the new password does not satisfy the configured `PasswordOptions`.

---

## Remediation

### Rotate the Seed:AdminPassword Configuration Value

1. **Generate a strong new password** that satisfies ASP.NET Core Identity's default requirements:
   - Minimum 6 characters (default; your configuration may require more).
   - At least one uppercase letter, one lowercase letter, one digit, and one non-alphanumeric character.

2. **Update the secret** in your secrets manager:

   **Kubernetes Secret:**
   ```bash
   kubectl create secret generic app-secrets \
     --from-literal=Seed__AdminPassword='<new-password>' \
     --dry-run=client -o yaml | kubectl apply -f -
   ```

   **Azure Key Vault:**
   ```bash
   az keyvault secret set \
     --vault-name <vault-name> \
     --name Seed--AdminPassword \
     --value '<new-password>'
   ```

   **`appsettings.json` (non-production only):**
   ```json
   {
     "Seed": {
       "AdminPassword": "<new-password>"
     }
   }
   ```

3. **Reset the existing administrator password** in the database directly (the seeding code only creates the user if it does not already exist — it does not update the password on subsequent runs):

   ```bash
   # Using the ASP.NET Core Identity UserManager via a one-off migration script,
   # or directly via the dotnet-user-secrets / admin CLI tool if available.

   # Alternatively, reset via the application's account management endpoint
   # (if exposed) or directly in the database using a new password hash generated
   # by ASP.NET Core Identity's PasswordHasher.
   ```

4. **Restart the application** to pick up the new configuration value:
   ```bash
   kubectl rollout restart deployment/<web-deployment>
   ```

5. **Verify** by logging in with the new password via the application's authentication endpoint.

### Emergency: Account Has Been Compromised

1. **Immediately disable the account** in the database:
   ```sql
   UPDATE "AspNetUsers"
   SET "LockoutEnabled" = true,
       "LockoutEnd" = '9999-12-31'
   WHERE "UserName" = 'administrator@localhost';
   ```

2. Follow the rotation steps above to set a new password.

3. Re-enable the account after the password has been rotated:
   ```sql
   UPDATE "AspNetUsers"
   SET "LockoutEnd" = NULL
   WHERE "UserName" = 'administrator@localhost';
   ```

4. Review audit logs for any actions taken by the compromised account.

---

## Prevention

- **Never hardcode credentials.** Update `TrySeedAsync()` to read the password from `IConfiguration["Seed:AdminPassword"]` and throw a startup exception if the value is not set in non-Development environments.
- **Secrets management.** Store `Seed:AdminPassword` in Azure Key Vault, AWS Secrets Manager, or Kubernetes Secrets — never in `appsettings.json` committed to source control.
- **Rotation policy.** Establish a credential rotation schedule (e.g., every 90 days) and automate it via your CI/CD pipeline.
- **Least privilege.** The seeded administrator account should only be used for initial setup. Create named user accounts for day-to-day operations and disable or delete the generic `administrator@localhost` account in production.
- **Password complexity.** Configure ASP.NET Core Identity `PasswordOptions` to enforce a minimum length of at least 12 characters and all character class requirements.
