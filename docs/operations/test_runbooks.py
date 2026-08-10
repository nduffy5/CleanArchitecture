"""
Tests for operational runbooks in docs/operations/.
These tests verify that all required runbook files exist, are valid Markdown,
and contain the required sections and content per the acceptance criteria.
"""

import os
import re
import pytest

OPERATIONS_DIR = os.path.join(os.path.dirname(__file__))

REQUIRED_FILES = [
    "README.md",
    "database-connectivity-failure.md",
    "health-check-interpretation.md",
    "todolist-service-unavailable.md",
    "seed-credential-rotation.md",
]


def read_file(filename):
    path = os.path.join(OPERATIONS_DIR, filename)
    with open(path, "r", encoding="utf-8") as f:
        return f.read()


# ---------------------------------------------------------------------------
# Existence tests
# ---------------------------------------------------------------------------

class TestRunbookFilesExist:
    @pytest.mark.parametrize("filename", REQUIRED_FILES)
    def test_file_exists(self, filename):
        path = os.path.join(OPERATIONS_DIR, filename)
        assert os.path.isfile(path), f"Expected runbook file to exist: {path}"


# ---------------------------------------------------------------------------
# README index tests
# ---------------------------------------------------------------------------

class TestReadmeIndex:
    def test_readme_has_h1_heading(self):
        content = read_file("README.md")
        assert re.search(r"^#\s+\S", content, re.MULTILINE), \
            "README.md must have an H1 heading"

    def test_readme_links_to_database_connectivity_runbook(self):
        content = read_file("README.md")
        assert "database-connectivity-failure.md" in content, \
            "README.md must link to database-connectivity-failure.md"

    def test_readme_links_to_health_check_runbook(self):
        content = read_file("README.md")
        assert "health-check-interpretation.md" in content, \
            "README.md must link to health-check-interpretation.md"

    def test_readme_links_to_todolist_service_unavailable_runbook(self):
        content = read_file("README.md")
        assert "todolist-service-unavailable.md" in content, \
            "README.md must link to todolist-service-unavailable.md"

    def test_readme_links_to_seed_credential_rotation_runbook(self):
        content = read_file("README.md")
        assert "seed-credential-rotation.md" in content, \
            "README.md must link to seed-credential-rotation.md"


# ---------------------------------------------------------------------------
# database-connectivity-failure.md tests
# ---------------------------------------------------------------------------

class TestDatabaseConnectivityRunbook:
    def test_has_symptoms_section(self):
        content = read_file("database-connectivity-failure.md")
        assert re.search(r"#+\s+Symptoms", content, re.IGNORECASE), \
            "database-connectivity-failure.md must have a Symptoms section"

    def test_has_diagnostic_steps_section(self):
        content = read_file("database-connectivity-failure.md")
        assert re.search(r"#+\s+Diagnostic", content, re.IGNORECASE), \
            "database-connectivity-failure.md must have a Diagnostic Steps section"

    def test_covers_connection_string_check(self):
        content = read_file("database-connectivity-failure.md")
        assert re.search(r"connection.?string", content, re.IGNORECASE), \
            "database-connectivity-failure.md must mention checking the connection string"

    def test_covers_postgresql_reachability(self):
        content = read_file("database-connectivity-failure.md")
        assert re.search(r"postgresql|postgres", content, re.IGNORECASE), \
            "database-connectivity-failure.md must mention PostgreSQL reachability"

    def test_covers_ef_core_migration_status(self):
        content = read_file("database-connectivity-failure.md")
        assert re.search(r"migration", content, re.IGNORECASE), \
            "database-connectivity-failure.md must mention EF Core migration status"

    def test_has_remediation_section(self):
        content = read_file("database-connectivity-failure.md")
        assert re.search(r"#+\s+Remediation", content, re.IGNORECASE), \
            "database-connectivity-failure.md must have a Remediation section"

    def test_has_h1_heading(self):
        content = read_file("database-connectivity-failure.md")
        assert re.search(r"^#\s+\S", content, re.MULTILINE), \
            "database-connectivity-failure.md must have an H1 heading"


# ---------------------------------------------------------------------------
# health-check-interpretation.md tests
# ---------------------------------------------------------------------------

class TestHealthCheckRunbook:
    def test_has_h1_heading(self):
        content = read_file("health-check-interpretation.md")
        assert re.search(r"^#\s+\S", content, re.MULTILINE), \
            "health-check-interpretation.md must have an H1 heading"

    def test_explains_health_endpoint(self):
        content = read_file("health-check-interpretation.md")
        assert "/health" in content, \
            "health-check-interpretation.md must explain the /health endpoint"

    def test_explains_alive_endpoint(self):
        content = read_file("health-check-interpretation.md")
        assert "/alive" in content, \
            "health-check-interpretation.md must explain the /alive endpoint"

    def test_explains_failing_response(self):
        content = read_file("health-check-interpretation.md")
        assert re.search(r"fail|unhealthy|degraded", content, re.IGNORECASE), \
            "health-check-interpretation.md must explain what a failing response means"

    def test_has_diagnostic_guidance(self):
        content = read_file("health-check-interpretation.md")
        assert re.search(r"diagnos|troubleshoot|investigate", content, re.IGNORECASE), \
            "health-check-interpretation.md must include diagnostic guidance"

    def test_has_symptoms_section(self):
        content = read_file("health-check-interpretation.md")
        assert re.search(r"#+\s+Symptoms", content, re.IGNORECASE), \
            "health-check-interpretation.md must have a Symptoms section"

    def test_has_remediation_section(self):
        content = read_file("health-check-interpretation.md")
        assert re.search(r"#+\s+Remediation", content, re.IGNORECASE), \
            "health-check-interpretation.md must have a Remediation section"


# ---------------------------------------------------------------------------
# todolist-service-unavailable.md tests
# ---------------------------------------------------------------------------

class TestTodoListServiceUnavailableRunbook:
    def test_has_h1_heading(self):
        content = read_file("todolist-service-unavailable.md")
        assert re.search(r"^#\s+\S", content, re.MULTILINE), \
            "todolist-service-unavailable.md must have an H1 heading"

    def test_mentions_http_503(self):
        content = read_file("todolist-service-unavailable.md")
        assert re.search(r"503", content), \
            "todolist-service-unavailable.md must mention HTTP 503 behavior"

    def test_mentions_polly_retry(self):
        content = read_file("todolist-service-unavailable.md")
        assert re.search(r"polly|retry|retries", content, re.IGNORECASE), \
            "todolist-service-unavailable.md must mention Polly retry behavior"

    def test_mentions_circuit_breaker(self):
        content = read_file("todolist-service-unavailable.md")
        assert re.search(r"circuit.?breaker", content, re.IGNORECASE), \
            "todolist-service-unavailable.md must mention circuit breaker guidance"

    def test_has_symptoms_section(self):
        content = read_file("todolist-service-unavailable.md")
        assert re.search(r"#+\s+Symptoms", content, re.IGNORECASE), \
            "todolist-service-unavailable.md must have a Symptoms section"

    def test_has_remediation_section(self):
        content = read_file("todolist-service-unavailable.md")
        assert re.search(r"#+\s+Remediation", content, re.IGNORECASE), \
            "todolist-service-unavailable.md must have a Remediation section"

    def test_has_diagnostic_steps_section(self):
        content = read_file("todolist-service-unavailable.md")
        assert re.search(r"#+\s+Diagnostic", content, re.IGNORECASE), \
            "todolist-service-unavailable.md must have a Diagnostic Steps section"


# ---------------------------------------------------------------------------
# seed-credential-rotation.md tests
# ---------------------------------------------------------------------------

class TestSeedCredentialRotationRunbook:
    def test_has_h1_heading(self):
        content = read_file("seed-credential-rotation.md")
        assert re.search(r"^#\s+\S", content, re.MULTILINE), \
            "seed-credential-rotation.md must have an H1 heading"

    def test_mentions_seed_admin_password(self):
        content = read_file("seed-credential-rotation.md")
        assert re.search(r"Seed.*AdminPassword|AdminPassword.*Seed|Seed:AdminPassword", content), \
            "seed-credential-rotation.md must mention the Seed:AdminPassword configuration key"

    def test_has_rotation_steps(self):
        content = read_file("seed-credential-rotation.md")
        assert re.search(r"rotat|updat|chang|replac", content, re.IGNORECASE), \
            "seed-credential-rotation.md must describe rotation/update steps"

    def test_has_symptoms_section(self):
        content = read_file("seed-credential-rotation.md")
        assert re.search(r"#+\s+Symptoms", content, re.IGNORECASE), \
            "seed-credential-rotation.md must have a Symptoms section"

    def test_has_remediation_section(self):
        content = read_file("seed-credential-rotation.md")
        assert re.search(r"#+\s+Remediation", content, re.IGNORECASE), \
            "seed-credential-rotation.md must have a Remediation section"

    def test_has_prevention_section(self):
        content = read_file("seed-credential-rotation.md")
        assert re.search(r"#+\s+Prevention", content, re.IGNORECASE), \
            "seed-credential-rotation.md must have a Prevention section"


# ---------------------------------------------------------------------------
# Generic Markdown validity tests (all runbooks)
# ---------------------------------------------------------------------------

class TestMarkdownValidity:
    @pytest.mark.parametrize("filename", REQUIRED_FILES)
    def test_file_is_not_empty(self, filename):
        content = read_file(filename)
        assert len(content.strip()) > 0, f"{filename} must not be empty"

    @pytest.mark.parametrize("filename", REQUIRED_FILES)
    def test_file_has_at_least_one_heading(self, filename):
        content = read_file(filename)
        assert re.search(r"^#+\s+\S", content, re.MULTILINE), \
            f"{filename} must contain at least one Markdown heading"

    @pytest.mark.parametrize("filename", REQUIRED_FILES)
    def test_no_broken_markdown_link_syntax(self, filename):
        content = read_file(filename)
        # Check that every [...] is followed by (...) or [...] (reference-style)
        # Simple heuristic: no lone '](' without a matching '['
        broken = re.findall(r"(?<!\!)\]\s*\((?!\s*http|\s*#|\s*\w)", content)
        # Allow relative links — just ensure no completely empty link targets
        empty_links = re.findall(r"\]\(\s*\)", content)
        assert not empty_links, \
            f"{filename} contains empty link targets: {empty_links}"

    @pytest.mark.parametrize("filename", REQUIRED_FILES)
    def test_consistent_runbook_structure(self, filename):
        """All runbooks (except README) must follow Symptoms → Diagnostic → Remediation structure."""
        if filename == "README.md":
            pytest.skip("README is an index, not a runbook")
        content = read_file(filename)
        assert re.search(r"#+\s+Symptoms", content, re.IGNORECASE), \
            f"{filename} must have a Symptoms section"
        assert re.search(r"#+\s+(Diagnostic|Diagnosis)", content, re.IGNORECASE), \
            f"{filename} must have a Diagnostic Steps section"
        assert re.search(r"#+\s+Remediation", content, re.IGNORECASE), \
            f"{filename} must have a Remediation section"
