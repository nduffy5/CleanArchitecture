"""
TDD tests for supply-chain pinning:
- nswag pinned to a semver in both package.json files
- GitHub Actions uses: lines reference 40-char SHA hashes
"""

import json
import re
import os

REPO_ROOT = os.path.join(os.path.dirname(__file__), "..", "..")

REACT_PKG = os.path.join(REPO_ROOT, "src/Web/ClientApp-React/package.json")
ANGULAR_PKG = os.path.join(REPO_ROOT, "src/Web/ClientApp/package.json")
BUILD_WF = os.path.join(REPO_ROOT, ".github/workflows/build.yml")
RELEASE_WF = os.path.join(REPO_ROOT, ".github/workflows/release.yml")

SEMVER_RE = re.compile(r"^\d+\.\d+\.\d+$")
SHA40_RE = re.compile(r"^[0-9a-f]{40}$")
USES_RE = re.compile(r"^\s+uses:\s+(.+)$", re.MULTILINE)


def load_json(path):
    with open(path) as f:
        return json.load(f)


def load_text(path):
    with open(path) as f:
        return f.read()


def _parse_action_ref(raw_ref):
    """
    Parse an action ref from a `uses:` line.
    Strips inline YAML comments (# ...) and whitespace.
    Returns (action_name, version_or_sha) tuple.
    """
    # Strip inline comment: everything from ' #' onwards
    ref = raw_ref.split(" #")[0].strip()
    if "@" in ref:
        action, version = ref.rsplit("@", 1)
        return action.strip(), version.strip()
    return ref.strip(), ""


# ── nswag version tests ──────────────────────────────────────────────────────

def test_react_nswag_not_latest():
    pkg = load_json(REACT_PKG)
    nswag_ver = pkg["devDependencies"]["nswag"]
    assert nswag_ver != "latest", (
        f"ClientApp-React nswag should not be 'latest', got: {nswag_ver}"
    )


def test_react_nswag_is_semver():
    pkg = load_json(REACT_PKG)
    nswag_ver = pkg["devDependencies"]["nswag"]
    assert SEMVER_RE.match(nswag_ver), (
        f"ClientApp-React nswag should be exact semver (X.Y.Z), got: {nswag_ver}"
    )


def test_react_nswag_is_14_series():
    pkg = load_json(REACT_PKG)
    nswag_ver = pkg["devDependencies"]["nswag"]
    assert nswag_ver.startswith("14."), (
        f"ClientApp-React nswag should be 14.x.x series, got: {nswag_ver}"
    )


def test_angular_nswag_not_latest():
    pkg = load_json(ANGULAR_PKG)
    nswag_ver = pkg["devDependencies"]["nswag"]
    assert nswag_ver != "latest", (
        f"ClientApp (Angular) nswag should not be 'latest', got: {nswag_ver}"
    )


def test_angular_nswag_is_semver():
    pkg = load_json(ANGULAR_PKG)
    nswag_ver = pkg["devDependencies"]["nswag"]
    assert SEMVER_RE.match(nswag_ver), (
        f"ClientApp (Angular) nswag should be exact semver (X.Y.Z), got: {nswag_ver}"
    )


def test_angular_nswag_is_14_series():
    pkg = load_json(ANGULAR_PKG)
    nswag_ver = pkg["devDependencies"]["nswag"]
    assert nswag_ver.startswith("14."), (
        f"ClientApp (Angular) nswag should be 14.x.x series, got: {nswag_ver}"
    )


def test_both_nswag_versions_match():
    react_ver = load_json(REACT_PKG)["devDependencies"]["nswag"]
    angular_ver = load_json(ANGULAR_PKG)["devDependencies"]["nswag"]
    assert react_ver == angular_ver, (
        f"Both package.json files should pin the same nswag version. "
        f"React: {react_ver}, Angular: {angular_ver}"
    )


# ── GitHub Actions SHA pinning tests ─────────────────────────────────────────

def _extract_uses_refs(workflow_text):
    """
    Return list of (action_name, sha_or_version) tuples from all `uses:` lines.
    Inline YAML comments are stripped before parsing.
    """
    results = []
    for m in USES_RE.finditer(workflow_text):
        raw = m.group(1)
        action, version = _parse_action_ref(raw)
        results.append((action, version))
    return results


def test_build_workflow_no_mutable_tags():
    text = load_text(BUILD_WF)
    refs = _extract_uses_refs(text)
    assert refs, "build.yml should have at least one uses: line"
    mutable = []
    for action, version in refs:
        if version and not SHA40_RE.match(version):
            mutable.append(f"{action}@{version}")
    assert not mutable, (
        f"build.yml has mutable action refs (should be 40-char SHA): {mutable}"
    )


def test_release_workflow_no_mutable_tags():
    text = load_text(RELEASE_WF)
    refs = _extract_uses_refs(text)
    assert refs, "release.yml should have at least one uses: line"
    mutable = []
    for action, version in refs:
        if version and not SHA40_RE.match(version):
            mutable.append(f"{action}@{version}")
    assert not mutable, (
        f"release.yml has mutable action refs (should be 40-char SHA): {mutable}"
    )


def test_build_workflow_uses_sha_for_checkout():
    text = load_text(BUILD_WF)
    assert "actions/checkout@" in text, "build.yml should use actions/checkout"
    refs = _extract_uses_refs(text)
    for action, version in refs:
        if action == "actions/checkout":
            assert SHA40_RE.match(version), (
                f"actions/checkout in build.yml should use SHA, got: {version}"
            )


def test_release_workflow_uses_sha_for_checkout():
    text = load_text(RELEASE_WF)
    assert "actions/checkout@" in text, "release.yml should use actions/checkout"
    refs = _extract_uses_refs(text)
    for action, version in refs:
        if action == "actions/checkout":
            assert SHA40_RE.match(version), (
                f"actions/checkout in release.yml should use SHA, got: {version}"
            )


def test_release_workflow_uses_sha_for_upload_artifact():
    text = load_text(RELEASE_WF)
    assert "actions/upload-artifact@" in text, "release.yml should use actions/upload-artifact"
    refs = _extract_uses_refs(text)
    for action, version in refs:
        if action == "actions/upload-artifact":
            assert SHA40_RE.match(version), (
                f"actions/upload-artifact in release.yml should use SHA, got: {version}"
            )


if __name__ == "__main__":
    import sys
    tests = [v for k, v in list(globals().items()) if k.startswith("test_")]
    failures = []
    for t in tests:
        try:
            t()
            print(f"  PASS  {t.__name__}")
        except AssertionError as e:
            print(f"  FAIL  {t.__name__}: {e}")
            failures.append(t.__name__)
        except Exception as e:
            print(f"  ERROR {t.__name__}: {e}")
            failures.append(t.__name__)
    print(f"\n{len(tests) - len(failures)}/{len(tests)} passed")
    sys.exit(1 if failures else 0)
