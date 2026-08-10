"""
TDD tests for the secret-scan GitHub Actions workflow and gitleaks configuration.

These tests verify the acceptance criteria:
1. .github/workflows/secret-scan.yml exists and contains a job that runs gitleaks/gitleaks-action
2. The workflow runs on push and pull_request triggers targeting the main branch
3. A .gitleaks.toml exists at the repository root
"""

import os
import sys
import unittest
import yaml

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
WORKFLOW_PATH = os.path.join(REPO_ROOT, ".github", "workflows", "secret-scan.yml")
GITLEAKS_TOML_PATH = os.path.join(REPO_ROOT, ".gitleaks.toml")


class TestSecretScanWorkflowExists(unittest.TestCase):
    """Test that the secret-scan workflow file exists and is valid YAML."""

    def test_workflow_file_exists(self):
        """AC: .github/workflows/secret-scan.yml must exist."""
        self.assertTrue(
            os.path.isfile(WORKFLOW_PATH),
            f"Expected workflow file at {WORKFLOW_PATH} but it does not exist.",
        )

    def test_workflow_file_is_valid_yaml(self):
        """The workflow file must be parseable as valid YAML."""
        self.assertTrue(os.path.isfile(WORKFLOW_PATH), "Workflow file does not exist.")
        with open(WORKFLOW_PATH, "r") as f:
            content = f.read()
        try:
            parsed = yaml.safe_load(content)
        except yaml.YAMLError as exc:
            self.fail(f"secret-scan.yml is not valid YAML: {exc}")
        self.assertIsNotNone(parsed, "secret-scan.yml parsed to None (empty file).")


class TestSecretScanWorkflowTriggers(unittest.TestCase):
    """Test that the workflow triggers are correctly configured."""

    def _load_workflow(self):
        with open(WORKFLOW_PATH, "r") as f:
            return yaml.safe_load(f.read())

    def test_workflow_triggers_on_push_to_main(self):
        """AC: The workflow must trigger on push targeting the main branch."""
        wf = self._load_workflow()
        on = wf.get("on", wf.get(True, {}))  # 'on' can parse as True in YAML
        self.assertIn(
            "push", on,
            "Workflow 'on' block must include a 'push' trigger.",
        )
        push_cfg = on["push"]
        branches = push_cfg.get("branches", [])
        self.assertIn(
            "main", branches,
            f"push trigger must target 'main' branch, got: {branches}",
        )

    def test_workflow_triggers_on_pull_request_to_main(self):
        """AC: The workflow must trigger on pull_request targeting the main branch."""
        wf = self._load_workflow()
        on = wf.get("on", wf.get(True, {}))
        self.assertIn(
            "pull_request", on,
            "Workflow 'on' block must include a 'pull_request' trigger.",
        )
        pr_cfg = on["pull_request"]
        branches = pr_cfg.get("branches", [])
        self.assertIn(
            "main", branches,
            f"pull_request trigger must target 'main' branch, got: {branches}",
        )


class TestSecretScanWorkflowJob(unittest.TestCase):
    """Test that the workflow contains a properly configured gitleaks job."""

    def _load_workflow(self):
        with open(WORKFLOW_PATH, "r") as f:
            return yaml.safe_load(f.read())

    def test_workflow_has_jobs(self):
        """The workflow must define at least one job."""
        wf = self._load_workflow()
        self.assertIn("jobs", wf, "Workflow must have a 'jobs' key.")
        self.assertGreater(len(wf["jobs"]), 0, "Workflow must define at least one job.")

    def test_workflow_has_secret_scan_job(self):
        """AC: The workflow must contain a job named 'secret-scan'."""
        wf = self._load_workflow()
        jobs = wf.get("jobs", {})
        self.assertIn(
            "secret-scan", jobs,
            f"Expected a job named 'secret-scan', found jobs: {list(jobs.keys())}",
        )

    def test_secret_scan_job_runs_on_ubuntu_latest(self):
        """The secret-scan job must run on ubuntu-latest."""
        wf = self._load_workflow()
        job = wf["jobs"]["secret-scan"]
        runs_on = job.get("runs-on", "")
        self.assertEqual(
            runs_on, "ubuntu-latest",
            f"secret-scan job must run on 'ubuntu-latest', got: '{runs_on}'",
        )

    def test_secret_scan_job_uses_gitleaks_action(self):
        """AC: The secret-scan job must use the gitleaks/gitleaks-action."""
        wf = self._load_workflow()
        job = wf["jobs"]["secret-scan"]
        steps = job.get("steps", [])
        self.assertGreater(len(steps), 0, "secret-scan job must have at least one step.")

        gitleaks_steps = [
            s for s in steps
            if isinstance(s.get("uses", ""), str)
            and s["uses"].startswith("gitleaks/gitleaks-action")
        ]
        self.assertGreater(
            len(gitleaks_steps), 0,
            f"No step using 'gitleaks/gitleaks-action' found. Steps: {[s.get('uses') for s in steps]}",
        )

    def test_gitleaks_action_pinned_to_v2_or_sha(self):
        """The gitleaks action must be pinned to v2 or a commit SHA (not floating 'latest')."""
        wf = self._load_workflow()
        job = wf["jobs"]["secret-scan"]
        steps = job.get("steps", [])

        gitleaks_steps = [
            s for s in steps
            if isinstance(s.get("uses", ""), str)
            and s["uses"].startswith("gitleaks/gitleaks-action")
        ]
        self.assertGreater(len(gitleaks_steps), 0, "No gitleaks step found.")

        for step in gitleaks_steps:
            uses = step["uses"]
            # Must have a version specifier after '@'
            self.assertIn(
                "@", uses,
                f"gitleaks action ref must include '@<version>', got: '{uses}'",
            )
            ref = uses.split("@", 1)[1]
            self.assertTrue(
                len(ref) > 0,
                f"gitleaks action ref after '@' must not be empty, got: '{uses}'",
            )
            # Must not be 'latest'
            self.assertNotEqual(
                ref.lower(), "latest",
                f"gitleaks action must not use floating 'latest' tag, got: '{uses}'",
            )

    def test_gitleaks_step_has_github_token_env(self):
        """The gitleaks step must configure GITHUB_TOKEN from secrets."""
        wf = self._load_workflow()
        job = wf["jobs"]["secret-scan"]
        steps = job.get("steps", [])

        gitleaks_steps = [
            s for s in steps
            if isinstance(s.get("uses", ""), str)
            and s["uses"].startswith("gitleaks/gitleaks-action")
        ]
        self.assertGreater(len(gitleaks_steps), 0, "No gitleaks step found.")

        for step in gitleaks_steps:
            env = step.get("env", {})
            self.assertIn(
                "GITHUB_TOKEN", env,
                f"gitleaks step must set GITHUB_TOKEN env var. env: {env}",
            )
            token_val = env["GITHUB_TOKEN"]
            self.assertIn(
                "secrets.GITHUB_TOKEN", token_val,
                f"GITHUB_TOKEN must reference secrets.GITHUB_TOKEN, got: '{token_val}'",
            )

    def test_workflow_has_checkout_step_before_gitleaks(self):
        """The job must check out code before running gitleaks."""
        wf = self._load_workflow()
        job = wf["jobs"]["secret-scan"]
        steps = job.get("steps", [])

        checkout_indices = [
            i for i, s in enumerate(steps)
            if isinstance(s.get("uses", ""), str)
            and s["uses"].startswith("actions/checkout")
        ]
        gitleaks_indices = [
            i for i, s in enumerate(steps)
            if isinstance(s.get("uses", ""), str)
            and s["uses"].startswith("gitleaks/gitleaks-action")
        ]

        self.assertGreater(len(checkout_indices), 0, "No actions/checkout step found.")
        self.assertGreater(len(gitleaks_indices), 0, "No gitleaks step found.")
        self.assertLess(
            min(checkout_indices), min(gitleaks_indices),
            "actions/checkout must appear before gitleaks/gitleaks-action in steps.",
        )


class TestGitleaksTomlExists(unittest.TestCase):
    """Test that the .gitleaks.toml configuration file exists at the repo root."""

    def test_gitleaks_toml_exists(self):
        """AC: .gitleaks.toml must exist at the repository root."""
        self.assertTrue(
            os.path.isfile(GITLEAKS_TOML_PATH),
            f"Expected .gitleaks.toml at {GITLEAKS_TOML_PATH} but it does not exist.",
        )

    def test_gitleaks_toml_is_not_empty(self):
        """The .gitleaks.toml file must not be empty."""
        self.assertTrue(os.path.isfile(GITLEAKS_TOML_PATH), ".gitleaks.toml does not exist.")
        with open(GITLEAKS_TOML_PATH, "r") as f:
            content = f.read().strip()
        self.assertGreater(
            len(content), 0,
            ".gitleaks.toml must not be empty.",
        )

    def test_gitleaks_toml_suppresses_test_fixture_passwords(self):
        """
        The .gitleaks.toml must contain allowlist rules to suppress false positives
        from test fixture strings (e.g. Administrator1! used in acceptance tests).
        """
        self.assertTrue(os.path.isfile(GITLEAKS_TOML_PATH), ".gitleaks.toml does not exist.")
        with open(GITLEAKS_TOML_PATH, "r") as f:
            content = f.read()
        # The config must reference the known test fixture paths or the specific string
        # so that gitleaks doesn't flag them as real secrets
        has_allowlist = (
            "allowlist" in content.lower()
            or "Administrator1!" in content
            or "StepDefinitions" in content
            or "AcceptanceTests" in content
            or "ApplicationDbContextInitialiser" in content
        )
        self.assertTrue(
            has_allowlist,
            "'.gitleaks.toml' must contain allowlist configuration to suppress "
            "false positives from test fixture strings containing 'Administrator1!'.",
        )


class TestWorkflowNameAndStructure(unittest.TestCase):
    """Test overall workflow name and structural correctness."""

    def _load_workflow(self):
        with open(WORKFLOW_PATH, "r") as f:
            return yaml.safe_load(f.read())

    def test_workflow_has_name(self):
        """The workflow should have a human-readable name."""
        wf = self._load_workflow()
        self.assertIn("name", wf, "Workflow must have a 'name' field.")
        self.assertGreater(
            len(str(wf["name"])), 0,
            "Workflow name must not be empty.",
        )

    def test_workflow_name_references_secret_scanning(self):
        """The workflow name should indicate it is for secret scanning."""
        wf = self._load_workflow()
        name = str(wf.get("name", "")).lower()
        self.assertTrue(
            "secret" in name or "gitleaks" in name or "scan" in name,
            f"Workflow name should reference secret scanning, got: '{wf.get('name')}'",
        )


if __name__ == "__main__":
    unittest.main(verbosity=2)
