"""
TDD tests for src/Web/Dockerfile.

These tests validate the Dockerfile structure and content without requiring
Docker to be installed in the test environment.
"""

import os
import re
import unittest

DOCKERFILE_PATH = os.path.join(os.path.dirname(__file__), "Dockerfile")


def read_dockerfile():
    with open(DOCKERFILE_PATH, "r") as f:
        return f.read()


def get_stages(content):
    """Return a list of (stage_name, stage_content) tuples."""
    # Split on FROM lines
    stage_pattern = re.compile(r"^FROM\s+.+$", re.MULTILINE)
    matches = list(stage_pattern.finditer(content))
    stages = []
    for i, match in enumerate(matches):
        start = match.start()
        end = matches[i + 1].start() if i + 1 < len(matches) else len(content)
        stage_content = content[start:end]
        # Extract AS name if present
        as_match = re.search(r"\bAS\s+(\S+)", match.group(), re.IGNORECASE)
        name = as_match.group(1).lower() if as_match else f"stage_{i}"
        stages.append((name, stage_content))
    return stages


class TestDockerfileExists(unittest.TestCase):
    def test_dockerfile_exists(self):
        """src/Web/Dockerfile must exist."""
        self.assertTrue(
            os.path.isfile(DOCKERFILE_PATH),
            f"Dockerfile not found at {DOCKERFILE_PATH}",
        )


class TestDockerfileMultiStage(unittest.TestCase):
    def setUp(self):
        self.content = read_dockerfile()
        self.stages = get_stages(self.content)
        self.stage_names = [name for name, _ in self.stages]

    def test_has_at_least_three_stages(self):
        """Dockerfile must have at least 3 stages (build, frontend, runtime)."""
        self.assertGreaterEqual(
            len(self.stages),
            3,
            f"Expected at least 3 stages, got {len(self.stages)}: {self.stage_names}",
        )

    def test_has_dotnet_sdk_build_stage(self):
        """Must have a stage based on the .NET SDK image."""
        from_lines = re.findall(r"^FROM\s+\S+", self.content, re.MULTILINE | re.IGNORECASE)
        sdk_stages = [
            line for line in from_lines
            if "sdk" in line.lower() and ("dotnet" in line.lower() or "mcr.microsoft.com" in line.lower())
        ]
        self.assertTrue(
            len(sdk_stages) >= 1,
            f"No .NET SDK stage found. FROM lines: {from_lines}",
        )

    def test_has_nodejs_frontend_stage(self):
        """Must have a stage based on a Node.js image."""
        from_lines = re.findall(r"^FROM\s+\S+.*$", self.content, re.MULTILINE | re.IGNORECASE)
        node_stages = [
            line for line in from_lines
            if "node" in line.lower()
        ]
        self.assertTrue(
            len(node_stages) >= 1,
            f"No Node.js stage found. FROM lines: {from_lines}",
        )

    def test_has_aspnet_runtime_stage(self):
        """Must have a final stage based on the ASP.NET runtime image."""
        from_lines = re.findall(r"^FROM\s+\S+.*$", self.content, re.MULTILINE | re.IGNORECASE)
        runtime_stages = [
            line for line in from_lines
            if "aspnet" in line.lower() and "sdk" not in line.lower()
        ]
        self.assertTrue(
            len(runtime_stages) >= 1,
            f"No ASP.NET runtime stage found. FROM lines: {from_lines}",
        )


class TestDockerfileBuildStage(unittest.TestCase):
    def setUp(self):
        self.content = read_dockerfile()
        self.stages = get_stages(self.content)

    def _get_build_stage(self):
        """Return the content of the .NET SDK build/publish stage."""
        for name, content in self.stages:
            if "sdk" in content.split("\n")[0].lower():
                return name, content
        return None, None

    def test_build_stage_copies_solution_or_project_files(self):
        """Build stage must COPY project files."""
        _, stage = self._get_build_stage()
        self.assertIsNotNone(stage, "No SDK build stage found")
        self.assertRegex(
            stage,
            r"COPY\s+",
            "Build stage must have COPY instructions",
        )

    def test_build_stage_runs_dotnet_publish(self):
        """Build stage must run dotnet publish."""
        _, stage = self._get_build_stage()
        self.assertIsNotNone(stage, "No SDK build stage found")
        self.assertRegex(
            stage,
            r"dotnet\s+publish",
            "Build stage must run 'dotnet publish'",
        )

    def test_build_stage_publishes_web_project(self):
        """Build stage must publish the Web project."""
        _, stage = self._get_build_stage()
        self.assertIsNotNone(stage, "No SDK build stage found")
        # Should reference Web project
        self.assertRegex(
            stage,
            r"[Ww]eb",
            "Build stage must reference the Web project",
        )

    def test_build_stage_generates_openapi_spec(self):
        """Build stage must produce the OpenAPI spec (v1.json).
        
        The .NET SDK publish with Microsoft.Extensions.ApiDescription.Server
        generates wwwroot/openapi/v1.json as part of the publish output.
        The Dockerfile must ensure this is available for the frontend stage.
        """
        _, stage = self._get_build_stage()
        self.assertIsNotNone(stage, "No SDK build stage found")
        # The publish output directory should be referenced
        self.assertRegex(
            stage,
            r"publish|out",
            "Build stage must produce publish output",
        )


class TestDockerfileFrontendStage(unittest.TestCase):
    def setUp(self):
        self.content = read_dockerfile()
        self.stages = get_stages(self.content)

    def _get_node_stage(self):
        """Return the content of the Node.js frontend build stage."""
        for name, content in self.stages:
            if "node" in content.split("\n")[0].lower():
                return name, content
        return None, None

    def test_frontend_stage_copies_v1_json_from_build_stage(self):
        """Frontend stage must COPY v1.json from the .NET build stage.
        
        This is the critical nswag dependency: v1.json must be available
        before npm run build executes.
        """
        _, stage = self._get_node_stage()
        self.assertIsNotNone(stage, "No Node.js stage found")
        # Must copy v1.json from a previous stage
        self.assertRegex(
            stage,
            r"COPY\s+--from=\S+\s+.*v1\.json",
            "Frontend stage must COPY v1.json from the build stage",
        )

    def test_frontend_stage_copies_v1_json_to_correct_location(self):
        """v1.json must be copied to the location nswag.json expects: ../wwwroot/openapi/v1.json.
        
        nswag.json references: ../wwwroot/openapi/v1.json (relative to ClientApp-React/).
        So in the container, if ClientApp-React is at /app/ClientApp-React,
        v1.json must be at /app/wwwroot/openapi/v1.json.
        """
        _, stage = self._get_node_stage()
        self.assertIsNotNone(stage, "No Node.js stage found")
        # The copy destination should include wwwroot/openapi
        copy_lines = re.findall(r"COPY\s+--from=\S+\s+.*v1\.json.*", stage)
        self.assertTrue(len(copy_lines) > 0, "No COPY --from line for v1.json found")
        # Check destination includes openapi path
        has_openapi_path = any(
            "openapi" in line or "wwwroot" in line
            for line in copy_lines
        )
        self.assertTrue(
            has_openapi_path,
            f"v1.json copy destination should include openapi/wwwroot path. Lines: {copy_lines}",
        )

    def test_frontend_stage_runs_npm_ci(self):
        """Frontend stage must run npm ci (or npm install) to install dependencies."""
        _, stage = self._get_node_stage()
        self.assertIsNotNone(stage, "No Node.js stage found")
        self.assertRegex(
            stage,
            r"npm\s+(ci|install)",
            "Frontend stage must run npm ci or npm install",
        )

    def test_frontend_stage_runs_npm_build(self):
        """Frontend stage must run npm run build."""
        _, stage = self._get_node_stage()
        self.assertIsNotNone(stage, "No Node.js stage found")
        self.assertRegex(
            stage,
            r"npm\s+run\s+build",
            "Frontend stage must run npm run build",
        )

    def test_frontend_stage_uses_react_clientapp(self):
        """Frontend stage must use the React ClientApp (ClientApp-React)."""
        _, stage = self._get_node_stage()
        self.assertIsNotNone(stage, "No Node.js stage found")
        self.assertRegex(
            stage,
            r"ClientApp-React|ClientApp.React",
            "Frontend stage must reference ClientApp-React directory",
        )

    def test_npm_build_runs_after_v1_json_copy(self):
        """npm run build must appear after the COPY of v1.json in the frontend stage."""
        _, stage = self._get_node_stage()
        self.assertIsNotNone(stage, "No Node.js stage found")
        copy_match = re.search(r"COPY\s+--from=\S+\s+.*v1\.json", stage)
        build_match = re.search(r"npm\s+run\s+build", stage)
        self.assertIsNotNone(copy_match, "No COPY --from for v1.json found")
        self.assertIsNotNone(build_match, "No npm run build found")
        self.assertLess(
            copy_match.start(),
            build_match.start(),
            "v1.json COPY must appear before npm run build",
        )


class TestDockerfileRuntimeStage(unittest.TestCase):
    def setUp(self):
        self.content = read_dockerfile()
        self.stages = get_stages(self.content)

    def _get_runtime_stage(self):
        """Return the content of the final ASP.NET runtime stage."""
        # The last stage is the runtime stage
        if self.stages:
            return self.stages[-1]
        return None, None

    def test_runtime_stage_uses_aspnet_image(self):
        """Runtime stage must use the ASP.NET runtime image."""
        name, stage = self._get_runtime_stage()
        self.assertIsNotNone(stage, "No runtime stage found")
        self.assertRegex(
            stage.split("\n")[0],
            r"aspnet",
            "Runtime stage must use aspnet image",
        )

    def test_runtime_stage_copies_dotnet_publish_output(self):
        """Runtime stage must COPY the .NET publish output from the build stage."""
        _, stage = self._get_runtime_stage()
        self.assertIsNotNone(stage, "No runtime stage found")
        self.assertRegex(
            stage,
            r"COPY\s+--from=\S+",
            "Runtime stage must COPY from a previous stage",
        )

    def test_runtime_stage_copies_frontend_assets(self):
        """Runtime stage must COPY the built frontend static assets."""
        _, stage = self._get_runtime_stage()
        self.assertIsNotNone(stage, "No runtime stage found")
        # Should have at least 2 COPY --from instructions (dotnet publish + frontend)
        copy_from_lines = re.findall(r"COPY\s+--from=\S+", stage)
        self.assertGreaterEqual(
            len(copy_from_lines),
            2,
            f"Runtime stage must copy from at least 2 stages (publish + frontend). Found: {copy_from_lines}",
        )

    def test_runtime_stage_exposes_port(self):
        """Runtime stage must EXPOSE a port."""
        _, stage = self._get_runtime_stage()
        self.assertIsNotNone(stage, "No runtime stage found")
        self.assertRegex(
            stage,
            r"EXPOSE\s+\d+",
            "Runtime stage must EXPOSE a port",
        )

    def test_runtime_stage_has_entrypoint_or_cmd(self):
        """Runtime stage must have ENTRYPOINT or CMD."""
        _, stage = self._get_runtime_stage()
        self.assertIsNotNone(stage, "No runtime stage found")
        self.assertRegex(
            stage,
            r"ENTRYPOINT|CMD",
            "Runtime stage must have ENTRYPOINT or CMD",
        )

    def test_runtime_stage_sets_workdir(self):
        """Runtime stage must set WORKDIR."""
        _, stage = self._get_runtime_stage()
        self.assertIsNotNone(stage, "No runtime stage found")
        self.assertRegex(
            stage,
            r"WORKDIR\s+\S+",
            "Runtime stage must set WORKDIR",
        )

    def test_runtime_stage_frontend_assets_go_to_wwwroot(self):
        """Frontend assets must be copied into wwwroot in the runtime stage."""
        _, stage = self._get_runtime_stage()
        self.assertIsNotNone(stage, "No runtime stage found")
        # The frontend build output (build/) should go to wwwroot
        self.assertRegex(
            stage,
            r"wwwroot",
            "Runtime stage must copy frontend assets to wwwroot",
        )


class TestDockerfileBuildContext(unittest.TestCase):
    """Tests that verify the Dockerfile is designed to be built from repo root."""

    def setUp(self):
        self.content = read_dockerfile()

    def test_copies_from_src_directory(self):
        """Dockerfile must reference src/ paths (built from repo root)."""
        self.assertRegex(
            self.content,
            r"src/",
            "Dockerfile must reference src/ paths (built from repo root)",
        )

    def test_references_web_project(self):
        """Dockerfile must reference the Web project."""
        self.assertRegex(
            self.content,
            r"[Ww]eb\.csproj|src/Web",
            "Dockerfile must reference the Web project",
        )

    def test_references_dependent_projects(self):
        """Dockerfile must copy dependent projects (Application, Infrastructure, etc.)."""
        # The Web project depends on Application, Infrastructure, ServiceDefaults
        has_deps = (
            "Application" in self.content
            or "Infrastructure" in self.content
            or "ServiceDefaults" in self.content
        )
        self.assertTrue(
            has_deps,
            "Dockerfile must reference dependent projects (Application, Infrastructure, ServiceDefaults)",
        )


class TestDockerfileNetVersion(unittest.TestCase):
    """Tests that verify the correct .NET version is used."""

    def setUp(self):
        self.content = read_dockerfile()

    def test_uses_dotnet_10(self):
        """Dockerfile must use .NET 10 (as specified in global.json)."""
        self.assertRegex(
            self.content,
            r"10\.",
            "Dockerfile must use .NET 10",
        )


if __name__ == "__main__":
    unittest.main(verbosity=2)
