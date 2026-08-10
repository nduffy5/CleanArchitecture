"""
Additional targeted tests that map 1-to-1 with the acceptance criteria.
These complement the existing test_runbooks.py suite.
"""

import os
import re
import pytest

OPERATIONS_DIR = os.path.dirname(__file__)


def read_file(filename):
    path = os.path.join(OPERATIONS_DIR, filename)
    with open(path, "r", encoding="utf-8") as f:
        return f.read()


# ---------------------------------------------------------------------------
# AC1: docs/operations/README.md exists as an operational index linking to all runbooks
# ---------------------------------------------------------------------------

class TestAC1_ReadmeIndex:
    def test_readme_exists(self):
        assert os.path.isfile(os.path.join(OPERATIONS_DIR, "README.md"))

    def test_readme_links_all_four_runbooks(self):
        content = read_file("README.md")
        for runbook in [
            "database-connectivity-failure.md",
            "health-check-interpretation.md",
            "todolist-service-unavailable.md",
            "seed-credential-rotation.md",
        ]:
            assert runbook in content, f"README.md must link to {runbook}"

    def test_readme_is_an_index_with_table_or_list(self):
        content = read_file("README.md")
        # Should have either a Markdown table or a list of links
        has_table = "|" in content
        has_list = re.search(r"^[-*]\s+\[", content, re.MULTILINE) is not None
        assert has_table or has_list, \
            "README.md should contain a table or list linking to runbooks"


# ---------------------------------------------------------------------------
# AC2: database-connectivity-failure.md — symptoms, connection string, PostgreSQL
#       reachability, EF Core migration status, remediation
# ---------------------------------------------------------------------------

class TestAC2_DatabaseConnectivityFailure:
    def test_file_exists(self):
        assert os.path.isfile(os.path.join(OPERATIONS_DIR, "database-connectivity-failure.md"))

    def test_has_symptoms_section(self):
        content = read_file("database-connectivity-failure.md")
        assert re.search(r"^#+\s+Symptoms", content, re.MULTILINE | re.IGNORECASE)

    def test_check_connection_string_step(self):
        content = read_file("database-connectivity-failure.md")
        # Must explicitly mention checking the connection string
        assert re.search(r"connection.?string", content, re.IGNORECASE), \
            "Must cover checking the connection string"

    def test_verify_postgresql_reachability_step(self):
        content = read_file("database-connectivity-failure.md")
        # Must mention verifying PostgreSQL is reachable
        assert re.search(r"(pg_isready|psql|reachab|running)", content, re.IGNORECASE), \
            "Must cover verifying PostgreSQL reachability"

    def test_ef_core_migration_status_step(self):
        content = read_file("database-connectivity-failure.md")
        # Must mention EF Core migration status check
        assert re.search(r"dotnet ef (migrations|database)", content, re.IGNORECASE) or \
               re.search(r"migration.*(status|pending|list)", content, re.IGNORECASE), \
            "Must cover checking EF Core migration status"

    def test_has_remediation_section(self):
        content = read_file("database-connectivity-failure.md")
        assert re.search(r"^#+\s+Remediation", content, re.MULTILINE | re.IGNORECASE)


# ---------------------------------------------------------------------------
# AC3: health-check-interpretation.md — /health, /alive, failing response, diagnosis
# ---------------------------------------------------------------------------

class TestAC3_HealthCheckInterpretation:
    def test_file_exists(self):
        assert os.path.isfile(os.path.join(OPERATIONS_DIR, "health-check-interpretation.md"))

    def test_explains_health_endpoint(self):
        content = read_file("health-check-interpretation.md")
        assert "/health" in content, "Must explain the /health endpoint"

    def test_explains_alive_endpoint(self):
        content = read_file("health-check-interpretation.md")
        assert "/alive" in content, "Must explain the /alive endpoint"

    def test_explains_what_health_checks(self):
        content = read_file("health-check-interpretation.md")
        # Should describe what each endpoint checks
        assert re.search(r"readiness|liveness|dependency|check", content, re.IGNORECASE), \
            "Must explain what /health and /alive check"

    def test_explains_failing_response_meaning(self):
        content = read_file("health-check-interpretation.md")
        assert re.search(r"unhealthy|degraded|fail", content, re.IGNORECASE), \
            "Must explain what a failing response means"

    def test_has_diagnostic_steps(self):
        content = read_file("health-check-interpretation.md")
        assert re.search(r"diagnos|troubleshoot|investigate|curl|query", content, re.IGNORECASE), \
            "Must include how to diagnose a failing health check"


# ---------------------------------------------------------------------------
# AC4: todolist-service-unavailable.md — HTTP 503, Polly retry, circuit breaker
# ---------------------------------------------------------------------------

class TestAC4_TodoListServiceUnavailable:
    def test_file_exists(self):
        assert os.path.isfile(os.path.join(OPERATIONS_DIR, "todolist-service-unavailable.md"))

    def test_mentions_http_503_behavior(self):
        content = read_file("todolist-service-unavailable.md")
        assert "503" in content, "Must mention expected HTTP 503 behavior"

    def test_mentions_polly_retry_behavior(self):
        content = read_file("todolist-service-unavailable.md")
        assert re.search(r"polly", content, re.IGNORECASE), \
            "Must mention Polly retry behavior"
        assert re.search(r"retr(y|ies)", content, re.IGNORECASE), \
            "Must describe retry behavior"

    def test_mentions_circuit_breaker_guidance(self):
        content = read_file("todolist-service-unavailable.md")
        assert re.search(r"circuit.?breaker", content, re.IGNORECASE), \
            "Must include circuit breaker guidance"

    def test_circuit_breaker_open_state_described(self):
        content = read_file("todolist-service-unavailable.md")
        assert re.search(r"open|half.?open|break", content, re.IGNORECASE), \
            "Must describe circuit breaker open/half-open state"

    def test_has_symptoms_section(self):
        content = read_file("todolist-service-unavailable.md")
        assert re.search(r"^#+\s+Symptoms", content, re.MULTILINE | re.IGNORECASE)

    def test_has_remediation_section(self):
        content = read_file("todolist-service-unavailable.md")
        assert re.search(r"^#+\s+Remediation", content, re.MULTILINE | re.IGNORECASE)


# ---------------------------------------------------------------------------
# AC5: seed-credential-rotation.md — Seed:AdminPassword rotation
# ---------------------------------------------------------------------------

class TestAC5_SeedCredentialRotation:
    def test_file_exists(self):
        assert os.path.isfile(os.path.join(OPERATIONS_DIR, "seed-credential-rotation.md"))

    def test_mentions_seed_admin_password_key(self):
        content = read_file("seed-credential-rotation.md")
        # Must reference the exact config key
        assert re.search(r"Seed[:\s_]+AdminPassword|Seed__AdminPassword", content), \
            "Must document the Seed:AdminPassword configuration key"

    def test_describes_how_to_rotate(self):
        content = read_file("seed-credential-rotation.md")
        assert re.search(r"rotat|updat|replac|chang", content, re.IGNORECASE), \
            "Must describe how to rotate the credential"

    def test_has_symptoms_section(self):
        content = read_file("seed-credential-rotation.md")
        assert re.search(r"^#+\s+Symptoms", content, re.MULTILINE | re.IGNORECASE)

    def test_has_remediation_section(self):
        content = read_file("seed-credential-rotation.md")
        assert re.search(r"^#+\s+Remediation", content, re.MULTILINE | re.IGNORECASE)


# ---------------------------------------------------------------------------
# AC6: All runbook files are valid Markdown that renders correctly on GitHub
# ---------------------------------------------------------------------------

class TestAC6_ValidMarkdown:
    RUNBOOK_FILES = [
        "README.md",
        "database-connectivity-failure.md",
        "health-check-interpretation.md",
        "todolist-service-unavailable.md",
        "seed-credential-rotation.md",
    ]

    @pytest.mark.parametrize("filename", RUNBOOK_FILES)
    def test_file_not_empty(self, filename):
        content = read_file(filename)
        assert len(content.strip()) > 0

    @pytest.mark.parametrize("filename", RUNBOOK_FILES)
    def test_has_h1_heading(self, filename):
        content = read_file(filename)
        assert re.search(r"^#\s+\S", content, re.MULTILINE), \
            f"{filename} must start with an H1 heading"

    @pytest.mark.parametrize("filename", RUNBOOK_FILES)
    def test_no_empty_link_targets(self, filename):
        content = read_file(filename)
        empty_links = re.findall(r"\]\(\s*\)", content)
        assert not empty_links, f"{filename} has empty link targets: {empty_links}"

    @pytest.mark.parametrize("filename", RUNBOOK_FILES)
    def test_code_blocks_are_closed(self, filename):
        content = read_file(filename)
        # Count triple-backtick occurrences — must be even (each block opens and closes)
        backtick_blocks = re.findall(r"^```", content, re.MULTILINE)
        assert len(backtick_blocks) % 2 == 0, \
            f"{filename} has unclosed code blocks (odd number of ``` markers: {len(backtick_blocks)})"

    @pytest.mark.parametrize("filename", RUNBOOK_FILES)
    def test_internal_links_resolve(self, filename):
        """All relative .md links in a file must point to existing files."""
        content = read_file(filename)
        relative_links = re.findall(r"\]\(([^)]+\.md[^)]*)\)", content)
        for link in relative_links:
            # Strip any anchor fragment
            link_path = link.split("#")[0]
            target = os.path.join(OPERATIONS_DIR, link_path)
            assert os.path.isfile(target), \
                f"{filename} contains a broken link to '{link_path}' (resolved: {target})"
