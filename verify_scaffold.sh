#!/usr/bin/env bash
set -euo pipefail

REPO="/workspace/a3150846-bd61-4562-8943-e1b7e3b02cf7/worker-1/repo"
PASS=0
FAIL=0

check() {
  local desc="$1"
  local result="$2"
  if [ "$result" = "true" ]; then
    echo "  PASS: $desc"
    PASS=$((PASS+1))
  else
    echo "  FAIL: $desc"
    FAIL=$((FAIL+1))
  fi
}

echo "=== Criterion 1: TodoListService.csproj exists and targets net10.0 ==="
CSPROJ="$REPO/src/TodoListService/TodoListService.csproj"
if [ -f "$CSPROJ" ]; then
  check "TodoListService.csproj exists" "true"
else
  check "TodoListService.csproj exists" "false"
fi

if grep -q '<TargetFramework>net10.0</TargetFramework>' "$CSPROJ" 2>/dev/null; then
  check "Targets net10.0" "true"
else
  check "Targets net10.0" "false"
fi

echo ""
echo "=== Criterion 2: Program.cs exists with minimal ASP.NET Core host ==="
PROGRAM="$REPO/src/TodoListService/Program.cs"
if [ -f "$PROGRAM" ]; then
  check "Program.cs exists" "true"
else
  check "Program.cs exists" "false"
fi

if grep -q 'WebApplication.CreateBuilder' "$PROGRAM" 2>/dev/null; then
  check "Program.cs contains WebApplication.CreateBuilder" "true"
else
  check "Program.cs contains WebApplication.CreateBuilder" "false"
fi

if grep -q 'app.Run()' "$PROGRAM" 2>/dev/null; then
  check "Program.cs calls app.Run()" "true"
else
  check "Program.cs calls app.Run()" "false"
fi

echo ""
echo "=== Criterion 3: Project added to CleanArchitecture.slnx ==="
SLNX="$REPO/CleanArchitecture.slnx"
if grep -q 'src/TodoListService/TodoListService.csproj' "$SLNX" 2>/dev/null; then
  check "TodoListService.csproj in CleanArchitecture.slnx" "true"
else
  check "TodoListService.csproj in CleanArchitecture.slnx" "false"
fi

echo ""
echo "=== Criterion 4: dotnet build succeeds with zero errors ==="
export PATH="$PATH:/tmp/dotnet_bin"
BUILD_OUTPUT=$(dotnet build "$CSPROJ" 2>&1)
BUILD_EXIT=$?
echo "$BUILD_OUTPUT" | tail -5
if [ $BUILD_EXIT -eq 0 ] && echo "$BUILD_OUTPUT" | grep -q "Build succeeded"; then
  check "dotnet build succeeds" "true"
else
  check "dotnet build succeeds" "false"
fi

if echo "$BUILD_OUTPUT" | grep -qE "^\s+0 Error"; then
  check "Zero build errors" "true"
else
  check "Zero build errors" "false"
fi

echo ""
echo "=== Criterion 5: Folder structure exists ==="
for dir in Domain Application Infrastructure Endpoints; do
  if [ -d "$REPO/src/TodoListService/$dir" ]; then
    check "src/TodoListService/$dir/ exists" "true"
  else
    check "src/TodoListService/$dir/ exists" "false"
  fi
done

echo ""
echo "=== Criterion 6: Program.cs calls app.MapDefaultEndpoints() ==="
if grep -q 'app.MapDefaultEndpoints()' "$PROGRAM" 2>/dev/null; then
  check "Program.cs calls app.MapDefaultEndpoints()" "true"
else
  check "Program.cs calls app.MapDefaultEndpoints()" "false"
fi

if grep -q 'AddServiceDefaults' "$PROGRAM" 2>/dev/null; then
  check "Program.cs calls builder.AddServiceDefaults()" "true"
else
  check "Program.cs calls builder.AddServiceDefaults()" "false"
fi

echo ""
echo "=== Summary ==="
echo "  Passed: $PASS"
echo "  Failed: $FAIL"

if [ $FAIL -eq 0 ]; then
  echo "ALL CRITERIA MET"
  exit 0
else
  echo "SOME CRITERIA FAILED"
  exit 1
fi
