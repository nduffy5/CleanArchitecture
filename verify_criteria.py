#!/usr/bin/env python3
"""
Verification script for:
  - nswag pinned to 14.x.x (not 'latest') in both package.json files
  - All uses: lines in GitHub Actions workflows reference 40-char SHA hashes
"""

import json
import re
import sys
import os

REPO_ROOT = os.path.dirname(os.path.abspath(__file__))

results = []
failures = []

# ─────────────────────────────────────────────────────────────────────────────
# Criterion 1 & 2: nswag version in package.json files
# ─────────────────────────────────────────────────────────────────────────────
NSWAG_VERSION_PATTERN = re.compile(r'^\d+\.\d+\.\d+$')  # exact semver, no ^ ~ or 'latest'

pkg_files = [
    "src/Web/ClientApp-React/package.json",
    "src/Web/ClientApp/package.json",
]

for pkg_path in pkg_files:
    full_path = os.path.join(REPO_ROOT, pkg_path)
    with open(full_path) as f:
        pkg = json.load(f)

    # nswag can be in dependencies or devDependencies
    all_deps = {}
    all_deps.update(pkg.get("dependencies", {}))
    all_deps.update(pkg.get("devDependencies", {}))

    nswag_version = all_deps.get("nswag")
    if nswag_version is None:
        failures.append(f"FAIL [{pkg_path}]: 'nswag' not found in dependencies or devDependencies")
        continue

    # Must not be 'latest'
    if nswag_version == "latest":
        failures.append(f"FAIL [{pkg_path}]: nswag version is 'latest', must be pinned")
        continue

    # Must match 14.x.x pattern (exact semver starting with 14)
    if not NSWAG_VERSION_PATTERN.match(nswag_version):
        failures.append(
            f"FAIL [{pkg_path}]: nswag version '{nswag_version}' is not an exact semver pin (e.g. 14.7.1)"
        )
        continue

    major = int(nswag_version.split(".")[0])
    if major != 14:
        failures.append(
            f"FAIL [{pkg_path}]: nswag version '{nswag_version}' does not start with 14"
        )
        continue

    results.append(f"PASS [{pkg_path}]: nswag pinned to '{nswag_version}' (exact 14.x.x semver)")

# ─────────────────────────────────────────────────────────────────────────────
# Criterion 3: All uses: lines in workflow files use 40-char SHA hashes
# ─────────────────────────────────────────────────────────────────────────────
SHA40_PATTERN = re.compile(r'^[0-9a-f]{40}$')
USES_LINE_PATTERN = re.compile(r'uses:\s+(\S+)')

workflow_files = [
    ".github/workflows/build.yml",
    ".github/workflows/release.yml",
]

for wf_path in workflow_files:
    full_path = os.path.join(REPO_ROOT, wf_path)
    with open(full_path) as f:
        lines = f.readlines()

    file_ok = True
    for lineno, line in enumerate(lines, 1):
        m = USES_LINE_PATTERN.search(line)
        if not m:
            continue
        ref_full = m.group(1)  # e.g. actions/checkout@11d5960a326750d5838078e36cf38b85af677262

        if "@" not in ref_full:
            failures.append(
                f"FAIL [{wf_path}:{lineno}]: '{ref_full}' has no @ ref at all"
            )
            file_ok = False
            continue

        action, ref = ref_full.rsplit("@", 1)
        # Strip inline comment if any (shouldn't be in the ref itself, but be safe)
        ref = ref.split()[0]

        if not SHA40_PATTERN.match(ref):
            failures.append(
                f"FAIL [{wf_path}:{lineno}]: '{ref_full}' uses ref '{ref}' which is NOT a 40-char SHA"
            )
            file_ok = False
        else:
            results.append(
                f"PASS [{wf_path}:{lineno}]: '{action}@{ref}' uses full 40-char SHA"
            )

    if file_ok:
        results.append(f"PASS [{wf_path}]: All uses: lines reference 40-char SHA hashes")

# ─────────────────────────────────────────────────────────────────────────────
# Criterion 4: npm ci check (static: verify package-lock.json exists and
#              nswag entry in it matches the pinned version)
# ─────────────────────────────────────────────────────────────────────────────
react_lock_path = os.path.join(REPO_ROOT, "src/Web/ClientApp-React/package-lock.json")
if os.path.exists(react_lock_path):
    with open(react_lock_path) as f:
        lock = json.load(f)

    # package-lock v2/v3 stores packages under "packages"
    packages = lock.get("packages", {})
    nswag_entry = packages.get("node_modules/nswag") or packages.get("nswag")

    if nswag_entry:
        lock_version = nswag_entry.get("version", "")
        if NSWAG_VERSION_PATTERN.match(lock_version) and lock_version.startswith("14."):
            results.append(
                f"PASS [package-lock.json]: nswag locked at '{lock_version}' — npm ci would install this exact version"
            )
        else:
            failures.append(
                f"FAIL [package-lock.json]: nswag locked version '{lock_version}' does not match 14.x.x"
            )
    else:
        failures.append(
            "FAIL [package-lock.json]: nswag entry not found in lockfile — npm ci may not work correctly"
        )
else:
    failures.append(
        "FAIL [ClientApp-React]: package-lock.json not found — npm ci requires a lockfile"
    )

# ─────────────────────────────────────────────────────────────────────────────
# Summary
# ─────────────────────────────────────────────────────────────────────────────
print("\n=== VERIFICATION RESULTS ===\n")
for r in results:
    print(r)
if failures:
    print()
    for f in failures:
        print(f)

print(f"\nTotal PASS: {len(results)}, Total FAIL: {len(failures)}")
sys.exit(0 if not failures else 1)
