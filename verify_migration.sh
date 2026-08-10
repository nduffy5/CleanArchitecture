#!/bin/bash
# Verification script for EF Core migration acceptance criteria

REPO_ROOT="/workspace/a3150846-bd61-4562-8943-e1b7e3b02cf7/worker-1/repo"
MIGRATIONS_DIR="$REPO_ROOT/src/Infrastructure/Data/Migrations"
PASS=0
FAIL=0

# Set up dotnet wrapper so dotnet-ef can find dotnet
mkdir -p /tmp/dotnet_bin
cat > /tmp/dotnet_bin/dotnet << 'WRAPPER'
#!/bin/bash
DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1 /tmp/dotnet/dotnet "$@"
WRAPPER
chmod +x /tmp/dotnet_bin/dotnet
export PATH="/tmp/dotnet_bin:$PATH"
export DOTNET_ROOT=/tmp/dotnet
export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1

echo "=== Verifying EF Core Migration Acceptance Criteria ==="
echo ""

# ---- Criterion 1: Migration files exist ----
echo "--- Criterion 1: Migration directory and files exist ---"

# Check directory exists
if [ -d "$MIGRATIONS_DIR" ]; then
    echo "PASS: Migrations directory exists: $MIGRATIONS_DIR"
    ((PASS++))
else
    echo "FAIL: Migrations directory does NOT exist: $MIGRATIONS_DIR"
    ((FAIL++))
fi

# Check InitialCreate.cs exists (with timestamp prefix)
INITIAL_CREATE=$(find "$MIGRATIONS_DIR" -name "*_InitialCreate.cs" ! -name "*.Designer.cs" 2>/dev/null)
if [ -n "$INITIAL_CREATE" ]; then
    echo "PASS: InitialCreate.cs found: $INITIAL_CREATE"
    ((PASS++))
else
    echo "FAIL: No *_InitialCreate.cs file found in $MIGRATIONS_DIR"
    ((FAIL++))
fi

# Check InitialCreate.Designer.cs exists
INITIAL_CREATE_DESIGNER=$(find "$MIGRATIONS_DIR" -name "*_InitialCreate.Designer.cs" 2>/dev/null)
if [ -n "$INITIAL_CREATE_DESIGNER" ]; then
    echo "PASS: InitialCreate.Designer.cs found: $INITIAL_CREATE_DESIGNER"
    ((PASS++))
else
    echo "FAIL: No *_InitialCreate.Designer.cs file found in $MIGRATIONS_DIR"
    ((FAIL++))
fi

# Check ApplicationDbContextModelSnapshot.cs exists
SNAPSHOT="$MIGRATIONS_DIR/ApplicationDbContextModelSnapshot.cs"
if [ -f "$SNAPSHOT" ]; then
    echo "PASS: ApplicationDbContextModelSnapshot.cs found"
    ((PASS++))
else
    echo "FAIL: ApplicationDbContextModelSnapshot.cs NOT found"
    ((FAIL++))
fi

echo ""

# ---- Criterion 2: Migration includes required tables ----
echo "--- Criterion 2: Migration includes TodoLists, TodoItems, and Identity tables ---"

MIGRATION_FILE=$(find "$MIGRATIONS_DIR" -name "*_InitialCreate.cs" ! -name "*.Designer.cs" 2>/dev/null)

if [ -n "$MIGRATION_FILE" ]; then
    # Check TodoLists table
    if grep -q '"TodoLists"' "$MIGRATION_FILE"; then
        echo "PASS: TodoLists table found in migration"
        ((PASS++))
    else
        echo "FAIL: TodoLists table NOT found in migration"
        ((FAIL++))
    fi

    # Check TodoItems table
    if grep -q '"TodoItems"' "$MIGRATION_FILE"; then
        echo "PASS: TodoItems table found in migration"
        ((PASS++))
    else
        echo "FAIL: TodoItems table NOT found in migration"
        ((FAIL++))
    fi

    # Check ASP.NET Core Identity tables
    IDENTITY_TABLES=("AspNetUsers" "AspNetRoles" "AspNetUserRoles" "AspNetUserClaims" "AspNetRoleClaims" "AspNetUserLogins" "AspNetUserTokens")
    for table in "${IDENTITY_TABLES[@]}"; do
        if grep -q "\"$table\"" "$MIGRATION_FILE"; then
            echo "PASS: Identity table '$table' found in migration"
            ((PASS++))
        else
            echo "FAIL: Identity table '$table' NOT found in migration"
            ((FAIL++))
        fi
    done
else
    echo "FAIL: Cannot check tables - migration file not found"
    ((FAIL++))
fi

echo ""

# ---- Criterion 3: dotnet ef migrations list shows InitialCreate ----
echo "--- Criterion 3: dotnet ef migrations list shows InitialCreate ---"

MIGRATIONS_LIST=$(cd "$REPO_ROOT" && /tmp/.dotnet/tools/dotnet-ef migrations list --project src/Infrastructure --startup-project src/Web 2>&1)
echo "Output: $MIGRATIONS_LIST"

if echo "$MIGRATIONS_LIST" | grep -q "InitialCreate"; then
    echo "PASS: InitialCreate appears in migrations list"
    ((PASS++))
else
    echo "FAIL: InitialCreate NOT found in migrations list"
    ((FAIL++))
fi

echo ""

# ---- Criterion 4: dotnet ef database update succeeds ----
echo "--- Criterion 4: dotnet ef database update succeeds against a fresh database ---"

# Remove existing SQLite db to simulate fresh database
rm -f "$REPO_ROOT/src/Web/CleanArchitecture.db"

DB_UPDATE=$(cd "$REPO_ROOT" && /tmp/.dotnet/tools/dotnet-ef database update --project src/Infrastructure --startup-project src/Web 2>&1)
DB_UPDATE_EXIT=$?

echo "Output: $DB_UPDATE"

if echo "$DB_UPDATE" | grep -q "Done\." && ! echo "$DB_UPDATE" | grep -qi "^error\|Error:"; then
    echo "PASS: database update succeeded (exit code: $DB_UPDATE_EXIT)"
    ((PASS++))
else
    echo "FAIL: database update failed (exit code: $DB_UPDATE_EXIT)"
    ((FAIL++))
fi

echo ""
echo "=== Summary ==="
echo "PASSED: $PASS"
echo "FAILED: $FAIL"
echo ""

if [ $FAIL -eq 0 ]; then
    echo "ALL CRITERIA MET"
    exit 0
else
    echo "SOME CRITERIA FAILED"
    exit 1
fi
