"""
Tests to verify the secret-scan CI workflow meets all acceptance criteria.

Acceptance Criteria:
1. .github/workflows/secret-scan.yml exists and contains a job that runs
   gitleaks/gitleaks-action.
2. Pushing a branch containing the string 'Administrator1!' in any tracked
   file causes the secret-scan job to FAIL.
3. The workflow runs on push and pull_request triggers targeting the main branch.
"""

import os
import re
import pytest
import yaml

REPO_ROOT = os.path.normpath(
    os.path.join(os.path.dirname(__file__), "..")
)
WORKFLOW_PATH = os.path.join(REPO_ROOT, ".github", "workflows", "secret-scan.yml")
GITLEAKS_TOML_PATH = os.path.join(REPO_ROOT, ".gitleaks.toml")


# ---------------------------------------------------------------------------
# Helpers
# ---------------------------------------------------------------------------

def load_workflow():
    """Load and return the raw text and parsed YAML of the workflow file."""
    with open(WORKFLOW_PATH, "r") as fh:
        raw = fh.read()
    # GitHub Actions uses `on:` which PyYAML parses as boolean True.
    data = yaml.safe_load(raw)
    return raw, data


def get_triggers(data):
    """Return the trigger dict regardless of whether the key is 'on' or True."""
    return data.get("on") or data.get(True) or {}


# ---------------------------------------------------------------------------
# Criterion 1 – File exists and contains a job that runs gitleaks-action
# ---------------------------------------------------------------------------

class TestWorkflowFileExists:
    def test_workflow_file_exists(self):
        """The workflow file must exist at the expected path."""
        assert os.path.isfile(WORKFLOW_PATH), (
            f"Expected workflow file not found: {WORKFLOW_PATH}"
        )

    def test_workflow_is_valid_yaml(self):
        """The workflow file must be valid YAML."""
        raw, data = load_workflow()
        assert data is not None, "Workflow YAML parsed to None"
        assert isinstance(data, dict), "Workflow YAML root must be a mapping"

    def test_workflow_has_secret_scan_job(self):
        """There must be a job named 'secret-scan'."""
        _, data = load_workflow()
        jobs = data.get("jobs", {})
        assert "secret-scan" in jobs, (
            f"No 'secret-scan' job found. Jobs present: {list(jobs.keys())}"
        )

    def test_secret_scan_job_uses_gitleaks_action(self):
        """The 'secret-scan' job must include a step that uses gitleaks/gitleaks-action."""
        _, data = load_workflow()
        job = data["jobs"]["secret-scan"]
        steps = job.get("steps", [])
        gitleaks_steps = [
            s for s in steps
            if isinstance(s.get("uses", ""), str)
            and s["uses"].startswith("gitleaks/gitleaks-action")
        ]
        assert len(gitleaks_steps) >= 1, (
            "No step using 'gitleaks/gitleaks-action' found in 'secret-scan' job. "
            f"Steps: {[s.get('uses') for s in steps]}"
        )

    def test_gitleaks_action_version_is_v2(self):
        """The gitleaks action should use the @v2 tag (or later)."""
        _, data = load_workflow()
        job = data["jobs"]["secret-scan"]
        steps = job.get("steps", [])
        gitleaks_steps = [
            s for s in steps
            if isinstance(s.get("uses", ""), str)
            and s["uses"].startswith("gitleaks/gitleaks-action")
        ]
        assert gitleaks_steps, "No gitleaks step found"
        uses_value = gitleaks_steps[0]["uses"]
        assert "@v2" in uses_value, (
            f"Expected gitleaks-action@v2, got: {uses_value}"
        )


# ---------------------------------------------------------------------------
# Criterion 2 – Pushing 'Administrator1!' in any tracked file MUST fail the job
# ---------------------------------------------------------------------------

class TestSecretDetectionCapability:
    """
    Verify that the string 'Administrator1!' is NOT suppressed/allowlisted
    in any gitleaks configuration, so that pushing it in any tracked file
    causes the secret-scan job to fail.
    """

    def test_workflow_does_not_allowlist_administrator_password(self):
        """
        The workflow YAML itself must not contain an allowlist/ignore rule
        that would suppress detection of 'Administrator1!'.
        """
        raw, _ = load_workflow()
        assert "Administrator1!" not in raw, (
            "The workflow file itself contains 'Administrator1!' which could "
            "suppress or bypass secret detection."
        )

    def test_no_gitleaks_toml_with_global_regex_allowlisting_administrator_password(self):
        """
        CRITERION 2: Pushing a branch containing 'Administrator1!' in any tracked
        file must cause the secret-scan job to FAIL.

        If a .gitleaks.toml exists with a global [allowlist] regexes entry matching
        'Administrator1!', gitleaks will suppress ALL findings of that string in
        ANY file — meaning the job would NOT fail, violating criterion 2.

        The allowlist must be path-scoped (per-rule allowlist) rather than a
        global regex suppression, OR the string must not be allowlisted at all.
        """
        if not os.path.isfile(GITLEAKS_TOML_PATH):
            # No config file means default gitleaks rules apply — criterion 2 can be met
            return

        with open(GITLEAKS_TOML_PATH) as fh:
            cfg_content = fh.read()

        # Check if there is a global [allowlist] section with Administrator1! as a regex.
        # In gitleaks TOML, [allowlist] at the top level is a GLOBAL allowlist.
        # A global regex allowlist for 'Administrator1!' means the string is suppressed
        # in ALL files, so pushing it in any tracked file would NOT fail the job.
        #
        # Per gitleaks docs: https://github.com/gitleaks/gitleaks/blob/master/README.md
        # Global allowlist regexes suppress findings regardless of which file they appear in.

        # Parse the TOML to check for global allowlist with Administrator1! regex
        # We use a simple regex-based check since tomllib may not be available
        global_allowlist_section = re.search(
            r'^\[allowlist\](.+?)(?=^\[|\Z)',
            cfg_content,
            re.MULTILINE | re.DOTALL
        )

        if global_allowlist_section:
            section_content = global_allowlist_section.group(1)
            # Check if Administrator1! appears in the regexes of this global allowlist
            if "Administrator1!" in section_content:
                # Check if there's a 'regexes' key in this section (not just in a comment)
                non_comment_lines = [
                    line for line in section_content.splitlines()
                    if not line.strip().startswith("#")
                ]
                non_comment_content = "\n".join(non_comment_lines)
                if "Administrator1!" in non_comment_content:
                    pytest.fail(
                        "CRITERION 2 VIOLATED: .gitleaks.toml has a global [allowlist] "
                        "with 'Administrator1!' in its regexes. This means gitleaks will "
                        "suppress ALL findings of 'Administrator1!' in ANY file, so "
                        "pushing a branch containing this string will NOT cause the "
                        "secret-scan job to fail.\n\n"
                        "Fix: Remove 'Administrator1!' from the global [allowlist] regexes, "
                        "or use per-rule allowlists scoped to specific paths instead.\n\n"
                        f"Offending section:\n{global_allowlist_section.group(0)}"
                    )

    def test_gitleaks_detects_administrator_password_if_available(self):
        """
        If gitleaks binary is available, run it against a temp file containing
        'Administrator1!' and assert it exits non-zero (secret detected).
        """
        import shutil
        import subprocess
        import tempfile

        gitleaks_bin = shutil.which("gitleaks")
        if gitleaks_bin is None:
            pytest.skip("gitleaks binary not available in PATH – skipping live scan test")

        with tempfile.TemporaryDirectory() as tmpdir:
            subprocess.run(["git", "init", tmpdir], check=True, capture_output=True)
            subprocess.run(
                ["git", "-C", tmpdir, "config", "user.email", "test@test.com"],
                check=True, capture_output=True
            )
            subprocess.run(
                ["git", "-C", tmpdir, "config", "user.name", "Test"],
                check=True, capture_output=True
            )

            secret_file = os.path.join(tmpdir, "config.txt")
            with open(secret_file, "w") as fh:
                fh.write("password=Administrator1!\n")

            subprocess.run(
                ["git", "-C", tmpdir, "add", "."],
                check=True, capture_output=True
            )
            subprocess.run(
                ["git", "-C", tmpdir, "commit", "-m", "add secret"],
                check=True, capture_output=True
            )

            result = subprocess.run(
                [gitleaks_bin, "detect", "--source", tmpdir, "--no-git"],
                capture_output=True, text=True
            )
            assert result.returncode != 0, (
                "gitleaks did NOT detect 'Administrator1!' – secret scan would pass "
                "when it should fail.\n"
                f"stdout: {result.stdout}\nstderr: {result.stderr}"
            )


# ---------------------------------------------------------------------------
# Criterion 3 – Workflow triggers: push and pull_request targeting main
# ---------------------------------------------------------------------------

class TestWorkflowTriggers:
    def test_workflow_triggers_on_push(self):
        """Workflow must trigger on 'push' events."""
        _, data = load_workflow()
        triggers = get_triggers(data)
        assert "push" in triggers, (
            f"'push' trigger not found. Triggers: {list(triggers.keys())}"
        )

    def test_workflow_triggers_on_pull_request(self):
        """Workflow must trigger on 'pull_request' events."""
        _, data = load_workflow()
        triggers = get_triggers(data)
        assert "pull_request" in triggers, (
            f"'pull_request' trigger not found. Triggers: {list(triggers.keys())}"
        )

    def test_push_targets_main_branch(self):
        """The push trigger must target the 'main' branch."""
        _, data = load_workflow()
        triggers = get_triggers(data)
        push_config = triggers.get("push", {}) or {}
        branches = push_config.get("branches", [])
        assert "main" in branches, (
            f"'push' trigger does not target 'main'. Branches: {branches}"
        )

    def test_pull_request_targets_main_branch(self):
        """The pull_request trigger must target the 'main' branch."""
        _, data = load_workflow()
        triggers = get_triggers(data)
        pr_config = triggers.get("pull_request", {}) or {}
        branches = pr_config.get("branches", [])
        assert "main" in branches, (
            f"'pull_request' trigger does not target 'main'. Branches: {branches}"
        )

    def test_workflow_has_both_push_and_pull_request_for_main(self):
        """Both push and pull_request triggers must target main (combined check)."""
        _, data = load_workflow()
        triggers = get_triggers(data)

        push_branches = (triggers.get("push") or {}).get("branches", [])
        pr_branches = (triggers.get("pull_request") or {}).get("branches", [])

        assert "main" in push_branches, (
            f"push trigger missing 'main'. Got: {push_branches}"
        )
        assert "main" in pr_branches, (
            f"pull_request trigger missing 'main'. Got: {pr_branches}"
        )


# ---------------------------------------------------------------------------
# Structural sanity checks
# ---------------------------------------------------------------------------

class TestWorkflowStructure:
    def test_workflow_has_name(self):
        """Workflow should have a human-readable name."""
        _, data = load_workflow()
        assert "name" in data, "Workflow is missing a 'name' field"

    def test_secret_scan_job_has_checkout_step(self):
        """The job should checkout the code before scanning."""
        _, data = load_workflow()
        job = data["jobs"]["secret-scan"]
        steps = job.get("steps", [])
        checkout_steps = [
            s for s in steps
            if isinstance(s.get("uses", ""), str)
            and s["uses"].startswith("actions/checkout")
        ]
        assert checkout_steps, "No 'actions/checkout' step found before gitleaks scan"

    def test_checkout_uses_full_history(self):
        """Checkout should fetch full history (fetch-depth: 0) for complete scanning."""
        _, data = load_workflow()
        job = data["jobs"]["secret-scan"]
        steps = job.get("steps", [])
        checkout_steps = [
            s for s in steps
            if isinstance(s.get("uses", ""), str)
            and s["uses"].startswith("actions/checkout")
        ]
        assert checkout_steps, "No checkout step found"
        fetch_depth = checkout_steps[0].get("with", {}).get("fetch-depth")
        assert fetch_depth == 0, (
            f"fetch-depth should be 0 for full history scan, got: {fetch_depth}"
        )

    def test_gitleaks_step_has_github_token(self):
        """The gitleaks step should have GITHUB_TOKEN set in env."""
        _, data = load_workflow()
        job = data["jobs"]["secret-scan"]
        steps = job.get("steps", [])
        gitleaks_steps = [
            s for s in steps
            if isinstance(s.get("uses", ""), str)
            and s["uses"].startswith("gitleaks/gitleaks-action")
        ]
        assert gitleaks_steps, "No gitleaks step found"
        env = gitleaks_steps[0].get("env", {})
        assert "GITHUB_TOKEN" in env, (
            f"GITHUB_TOKEN not set in gitleaks step env. Env: {env}"
        )
