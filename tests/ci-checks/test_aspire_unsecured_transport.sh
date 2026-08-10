#!/usr/bin/env bash
# TDD tests for ASPIRE_ALLOW_UNSECURED_TRANSPORT warning and CI guard
# Run from repo root: bash tests/ci-checks/test_aspire_unsecured_transport.sh

set -uo pipefail

PASS=0
FAIL=0
ERRORS=()

pass() { echo "  PASS: $1"; PASS=$((PASS + 1)); }
fail() { echo "  FAIL: $1"; FAIL=$((FAIL + 1)); ERRORS+=("$1"); }

echo "=== Test Suite: ASPIRE_ALLOW_UNSECURED_TRANSPORT guard ==="
echo ""

# ---------------------------------------------------------------
# Test 1: launchSettings.json has a _comment field warning about
#         ASPIRE_ALLOW_UNSECURED_TRANSPORT being development-only
# ---------------------------------------------------------------
echo "Test 1: launchSettings.json contains a _comment warning field"
LAUNCH="src/AppHost/Properties/launchSettings.json"
if grep -q '"_comment"' "$LAUNCH" && grep -q 'ASPIRE_ALLOW_UNSECURED_TRANSPORT' "$LAUNCH" && \
   grep -A2 '"_comment"' "$LAUNCH" | grep -qi 'development'; then
  pass "launchSettings.json has a _comment warning about development-only usage"
else
  fail "launchSettings.json is missing a _comment warning about ASPIRE_ALLOW_UNSECURED_TRANSPORT being development-only"
fi

# ---------------------------------------------------------------
# Test 2: The 'https' profile is the default (listed first) in
#         launchSettings.json
# ---------------------------------------------------------------
echo "Test 2: 'https' profile is the first (default) profile in launchSettings.json"
# The first profile key after "profiles": { should be "https"
FIRST_PROFILE=$(python3 -c "
import json, sys
with open('$LAUNCH') as f:
    data = json.load(f)
profiles = list(data.get('profiles', {}).keys())
print(profiles[0] if profiles else '')
")
if [ "$FIRST_PROFILE" = "https" ]; then
  pass "'https' is the first (default) profile"
else
  fail "'https' is NOT the first profile (found: '$FIRST_PROFILE'). The https profile must be listed first to be the default."
fi

# ---------------------------------------------------------------
# Test 3: build.yml contains a CI step that greps for
#         ASPIRE_ALLOW_UNSECURED_TRANSPORT=true in src/
# ---------------------------------------------------------------
echo "Test 3: build.yml has a CI step checking for ASPIRE_ALLOW_UNSECURED_TRANSPORT=true"
BUILD_YML=".github/workflows/build.yml"
if grep -q 'ASPIRE_ALLOW_UNSECURED_TRANSPORT' "$BUILD_YML"; then
  pass "build.yml references ASPIRE_ALLOW_UNSECURED_TRANSPORT"
else
  fail "build.yml does not contain a check for ASPIRE_ALLOW_UNSECURED_TRANSPORT"
fi

# ---------------------------------------------------------------
# Test 4: build.yml CI step excludes Properties directory
#         (to avoid false positive on launchSettings.json)
# ---------------------------------------------------------------
echo "Test 4: build.yml CI grep excludes the Properties directory"
if grep -qE '\-\-exclude-dir[= ]Properties|\-\-exclude-dir=Properties' "$BUILD_YML"; then
  pass "build.yml grep excludes Properties directory"
else
  fail "build.yml grep does not exclude Properties directory (would produce false positives)"
fi

# ---------------------------------------------------------------
# Test 5: The CI grep check actually passes on the current
#         codebase (no matches outside launchSettings.json)
# ---------------------------------------------------------------
echo "Test 5: CI grep check passes on current codebase (no matches outside Properties/)"
MATCHES=$(grep -r 'ASPIRE_ALLOW_UNSECURED_TRANSPORT=true' src/ \
  --include='*.json' --include='*.yaml' --include='*.yml' \
  --exclude-dir=Properties 2>/dev/null || true)
if [ -z "$MATCHES" ]; then
  pass "No ASPIRE_ALLOW_UNSECURED_TRANSPORT=true found outside Properties/ — CI check would pass"
else
  fail "Found ASPIRE_ALLOW_UNSECURED_TRANSPORT=true outside Properties/: $MATCHES"
fi

# ---------------------------------------------------------------
# Test 6: build.yml CI step is positioned before the build step
# ---------------------------------------------------------------
echo "Test 6: CI check step appears before 'Build solution' step in build.yml"
CHECK_LINE=$(grep -n 'ASPIRE_ALLOW_UNSECURED_TRANSPORT' "$BUILD_YML" | head -1 | cut -d: -f1)
BUILD_LINE=$(grep -n 'Build solution' "$BUILD_YML" | head -1 | cut -d: -f1)
if [ -n "$CHECK_LINE" ] && [ -n "$BUILD_LINE" ] && [ "$CHECK_LINE" -lt "$BUILD_LINE" ]; then
  pass "CI check step (line $CHECK_LINE) appears before Build solution step (line $BUILD_LINE)"
else
  fail "CI check step must appear before 'Build solution' step (check=$CHECK_LINE, build=$BUILD_LINE)"
fi

# ---------------------------------------------------------------
# Summary
# ---------------------------------------------------------------
echo ""
echo "=== Results: $PASS passed, $FAIL failed ==="
if [ "$FAIL" -gt 0 ]; then
  echo "Failed tests:"
  for err in "${ERRORS[@]}"; do
    echo "  - $err"
  done
  exit 1
fi
echo "All tests passed!"
exit 0
