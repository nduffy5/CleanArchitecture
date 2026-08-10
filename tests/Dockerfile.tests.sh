#!/usr/bin/env bash
# TDD tests for src/TodoListService/Dockerfile and .dockerignore
# Run from the repository root.
# Exit code 0 = all tests pass; non-zero = at least one failure.

set -uo pipefail

PASS=0
FAIL=0
ERRORS=()

pass() { echo "  PASS: $1"; PASS=$((PASS + 1)); }
fail() { echo "  FAIL: $1"; FAIL=$((FAIL + 1)); ERRORS+=("$1"); }

DOCKERFILE="src/TodoListService/Dockerfile"
DOCKERIGNORE=".dockerignore"

echo ""
echo "=== Dockerfile existence and structure tests ==="

# Test 1: Dockerfile exists
if [[ -f "$DOCKERFILE" ]]; then
  pass "Dockerfile exists at $DOCKERFILE"
else
  fail "Dockerfile does NOT exist at $DOCKERFILE"
fi

# Test 2: Build stage uses mcr.microsoft.com/dotnet/sdk:10.0
if grep -qE 'FROM\s+mcr\.microsoft\.com/dotnet/sdk:10\.0\s+AS\s+build' "$DOCKERFILE" 2>/dev/null; then
  pass "Build stage uses mcr.microsoft.com/dotnet/sdk:10.0 AS build"
else
  fail "Build stage does NOT use mcr.microsoft.com/dotnet/sdk:10.0 AS build"
fi

# Test 3: Runtime stage uses mcr.microsoft.com/dotnet/aspnet:10.0
if grep -qE 'FROM\s+mcr\.microsoft\.com/dotnet/aspnet:10\.0' "$DOCKERFILE" 2>/dev/null; then
  pass "Runtime stage uses mcr.microsoft.com/dotnet/aspnet:10.0"
else
  fail "Runtime stage does NOT use mcr.microsoft.com/dotnet/aspnet:10.0"
fi

# Test 4: dotnet publish uses -c Release
if grep -q '\-c Release' "$DOCKERFILE" 2>/dev/null; then
  pass "dotnet publish uses -c Release"
else
  fail "dotnet publish does NOT use -c Release"
fi

# Test 5: dotnet publish uses --no-restore
if grep -q '\-\-no-restore' "$DOCKERFILE" 2>/dev/null; then
  pass "dotnet publish uses --no-restore"
else
  fail "dotnet publish does NOT use --no-restore"
fi

# Test 6: dotnet restore is present (separate restore stage)
if grep -q 'dotnet restore' "$DOCKERFILE" 2>/dev/null; then
  pass "Dockerfile contains a dotnet restore step"
else
  fail "Dockerfile does NOT contain a dotnet restore step"
fi

# Test 7: Runtime stage runs as non-root user (USER app)
if grep -q 'USER app' "$DOCKERFILE" 2>/dev/null; then
  pass "Runtime stage sets USER app"
else
  fail "Runtime stage does NOT set USER app"
fi

# Test 8: ENTRYPOINT is set
if grep -q 'ENTRYPOINT' "$DOCKERFILE" 2>/dev/null; then
  pass "Dockerfile sets ENTRYPOINT"
else
  fail "Dockerfile does NOT set ENTRYPOINT"
fi

# Test 9: Port 8080 is exposed
if grep -q 'EXPOSE 8080' "$DOCKERFILE" 2>/dev/null; then
  pass "Dockerfile exposes port 8080"
else
  fail "Dockerfile does NOT expose port 8080"
fi

# Test 10: Multi-stage build has at least 2 FROM statements
FROM_COUNT=$(grep -c '^FROM ' "$DOCKERFILE" 2>/dev/null || echo 0)
if [[ "$FROM_COUNT" -ge 2 ]]; then
  pass "Dockerfile has $FROM_COUNT FROM statements (multi-stage)"
else
  fail "Dockerfile has only $FROM_COUNT FROM statement(s); expected at least 2 for multi-stage"
fi

# Test 11: Final stage copies from build stage (COPY --from=build)
if grep -qE 'COPY\s+--from=build' "$DOCKERFILE" 2>/dev/null; then
  pass "Final stage copies artifacts from build stage"
else
  fail "Final stage does NOT copy artifacts from build stage"
fi

# Test 12: SDK image is NOT used in the final/runtime stage
# The last FROM should reference aspnet, not sdk
LAST_FROM=$(grep '^FROM ' "$DOCKERFILE" 2>/dev/null | tail -1)
if echo "$LAST_FROM" | grep -q 'aspnet'; then
  pass "Final stage uses aspnet (not sdk) image"
else
  fail "Final stage does NOT use aspnet image (last FROM: $LAST_FROM)"
fi

echo ""
echo "=== .dockerignore tests ==="

# Test 13: .dockerignore exists
if [[ -f "$DOCKERIGNORE" ]]; then
  pass ".dockerignore exists at repository root"
else
  fail ".dockerignore does NOT exist at repository root"
fi

# Test 14: .dockerignore excludes **/obj
if grep -q '\*\*/obj' "$DOCKERIGNORE" 2>/dev/null; then
  pass ".dockerignore excludes **/obj"
else
  fail ".dockerignore does NOT exclude **/obj"
fi

# Test 15: .dockerignore excludes **/bin
if grep -q '\*\*/bin' "$DOCKERIGNORE" 2>/dev/null; then
  pass ".dockerignore excludes **/bin"
else
  fail ".dockerignore does NOT exclude **/bin"
fi

# Test 16: .dockerignore excludes **/node_modules
if grep -q '\*\*/node_modules' "$DOCKERIGNORE" 2>/dev/null; then
  pass ".dockerignore excludes **/node_modules"
else
  fail ".dockerignore does NOT exclude **/node_modules"
fi

# Test 17: .dockerignore excludes **/.git
if grep -q '\*\*/.git' "$DOCKERIGNORE" 2>/dev/null; then
  pass ".dockerignore excludes **/.git"
else
  fail ".dockerignore does NOT exclude **/.git"
fi

echo ""
echo "=== Summary ==="
echo "  Passed: $PASS"
echo "  Failed: $FAIL"

if [[ ${#ERRORS[@]} -gt 0 ]]; then
  echo ""
  echo "Failed tests:"
  for err in "${ERRORS[@]}"; do
    echo "  - $err"
  done
fi

echo ""
if [[ $FAIL -eq 0 ]]; then
  echo "All tests passed!"
  exit 0
else
  echo "$FAIL test(s) failed."
  exit 1
fi
