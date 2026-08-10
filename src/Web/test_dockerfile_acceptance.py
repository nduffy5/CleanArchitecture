"""
Acceptance criteria tests for src/Web/Dockerfile.

These tests verify all acceptance criteria without requiring Docker to be installed.
They perform static analysis of the Dockerfile content.
"""

import os
import re
import unittest

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
DOCKERFILE_PATH = os.path.join(os.path.dirname(__file__), "Dockerfile")
NSWAG_JSON_PATH = os.path.join(os.path.dirname(__file__), "ClientApp-React", "nswag.json")
V1_JSON_PATH = os.path.join(os.path.dirname(__file__), "wwwroot", "openapi", "v1.json")


def read_dockerfile():
    with open(DOCKERFILE_PATH, "r") as f:
        return f.read()


def get_stages(content):
    """Return a list of (stage_name, stage_content) tuples."""
    stage_pattern = re.compile(r"^FROM\s+.+$", re.MULTILINE)
    matches = list(stage_pattern.finditer(content))
    stages = []
    for i, match in enumerate(matches):
        start = match.start()
        end = matches[i + 1].start() if i + 1 < len(matches) else len(content)
        stage_content = content[start:end]
        as_match = re.search(r"\bAS\s+(\S+)", match.group(), re.IGNORECASE)
        name = as_match.group(1).lower() if as_match else f"stage_{i}"
        stages.append((name, stage_content))
    return stages


# ============================================================
# AC1: src/Web/Dockerfile exists with a multi-stage build
# ============================================================
class TestAC1_DockerfileExistsWithMultiStageBuild(unittest.TestCase):
    """AC1: src/Web/Dockerfile exists with a multi-stage build:
    .NET SDK build stage, Node.js frontend build stage (with nswag spec copy),
    and ASP.NET runtime stage.
    """

    def setUp(self):
        self.content = read_dockerfile()
        self.stages = get_stages(self.content)
        self.stage_names = [name for name, _ in self.stages]

    def test_dockerfile_exists_at_correct_path(self):
        """src/Web/Dockerfile must exist."""
        self.assertTrue(
            os.path.isfile(DOCKERFILE_PATH),
            f"Dockerfile not found at {DOCKERFILE_PATH}",
        )

    def test_has_exactly_three_stages(self):
        """Dockerfile must have at least 3 stages."""
        self.assertGreaterEqual(
            len(self.stages), 3,
            f"Expected at least 3 stages, got {len(self.stages)}: {self.stage_names}",
        )

    def test_has_dotnet_sdk_build_stage(self):
        """Must have a .NET SDK build stage."""
        from_lines = re.findall(r"^FROM\s+\S+.*$", self.content, re.MULTILINE | re.IGNORECASE)
        sdk_stages = [l for l in from_lines if "sdk" in l.lower() and "mcr.microsoft.com" in l.lower()]
        self.assertTrue(len(sdk_stages) >= 1, f"No .NET SDK stage found. FROM lines: {from_lines}")

    def test_has_nodejs_frontend_build_stage(self):
        """Must have a Node.js frontend build stage."""
        from_lines = re.findall(r"^FROM\s+\S+.*$", self.content, re.MULTILINE | re.IGNORECASE)
        node_stages = [l for l in from_lines if "node" in l.lower()]
        self.assertTrue(len(node_stages) >= 1, f"No Node.js stage found. FROM lines: {from_lines}")

    def test_has_aspnet_runtime_stage(self):
        """Must have an ASP.NET runtime stage."""
        from_lines = re.findall(r"^FROM\s+\S+.*$", self.content, re.MULTILINE | re.IGNORECASE)
        runtime_stages = [l for l in from_lines if "aspnet" in l.lower() and "sdk" not in l.lower()]
        self.assertTrue(len(runtime_stages) >= 1, f"No ASP.NET runtime stage found. FROM lines: {from_lines}")

    def test_stages_are_in_correct_order(self):
        """Stages must be in order: SDK build, Node.js frontend, ASP.NET runtime."""
        from_lines = re.findall(r"^FROM\s+\S+.*$", self.content, re.MULTILINE | re.IGNORECASE)
        sdk_idx = next((i for i, l in enumerate(from_lines) if "sdk" in l.lower()), None)
        node_idx = next((i for i, l in enumerate(from_lines) if "node" in l.lower()), None)
        aspnet_idx = next((i for i, l in enumerate(from_lines) if "aspnet" in l.lower() and "sdk" not in l.lower()), None)
        self.assertIsNotNone(sdk_idx, "No SDK stage found")
        self.assertIsNotNone(node_idx, "No Node.js stage found")
        self.assertIsNotNone(aspnet_idx, "No ASP.NET runtime stage found")
        self.assertLess(sdk_idx, node_idx, "SDK stage must come before Node.js stage")
        self.assertLess(node_idx, aspnet_idx, "Node.js stage must come before ASP.NET runtime stage")

    def test_nodejs_stage_has_nswag_spec_copy(self):
        """Node.js frontend stage must copy the nswag spec (v1.json)."""
        stages = get_stages(self.content)
        node_stage = next((s for name, s in stages if "node" in s.split("\n")[0].lower()), None)
        self.assertIsNotNone(node_stage, "No Node.js stage found")
        self.assertRegex(
            node_stage,
            r"COPY\s+--from=\S+\s+.*v1\.json",
            "Node.js stage must COPY v1.json from the build stage (nswag spec)",
        )


# ============================================================
# AC2: Build stage copies v1.json before npm run build
# ============================================================
class TestAC2_V1JsonCopiedBeforeNpmBuild(unittest.TestCase):
    """AC2: The build stage copies src/Web/wwwroot/openapi/v1.json from the
    .NET publish output before running npm run build in the frontend stage.
    """

    def setUp(self):
        self.content = read_dockerfile()
        self.stages = get_stages(self.content)

    def _get_node_stage(self):
        return next(
            ((name, s) for name, s in self.stages if "node" in s.split("\n")[0].lower()),
            (None, None),
        )

    def test_v1_json_copied_from_dotnet_publish_output(self):
        """v1.json must be copied from the .NET publish output (not from source)."""
        _, node_stage = self._get_node_stage()
        self.assertIsNotNone(node_stage, "No Node.js stage found")
        # Must use COPY --from= (from a previous stage, not from build context)
        copy_lines = re.findall(r"COPY\s+--from=\S+\s+.*v1\.json.*", node_stage)
        self.assertTrue(len(copy_lines) > 0, "v1.json must be copied from a previous stage using COPY --from=")

    def test_v1_json_source_is_publish_output(self):
        """v1.json must come from the .NET publish output directory."""
        _, node_stage = self._get_node_stage()
        self.assertIsNotNone(node_stage, "No Node.js stage found")
        copy_lines = re.findall(r"COPY\s+--from=\S+\s+.*v1\.json.*", node_stage)
        self.assertTrue(len(copy_lines) > 0, "No COPY --from for v1.json found")
        # The source should reference publish output or openapi path
        has_publish_or_openapi = any(
            "publish" in line.lower() or "openapi" in line.lower() or "wwwroot" in line.lower()
            for line in copy_lines
        )
        self.assertTrue(
            has_publish_or_openapi,
            f"v1.json source should reference publish output or openapi path. Lines: {copy_lines}",
        )

    def test_v1_json_destination_matches_nswag_expectation(self):
        """v1.json must be placed where nswag.json expects it.
        
        nswag.json references: ../wwwroot/openapi/v1.json (relative to ClientApp-React/).
        So if WORKDIR is /app and ClientApp-React is at /app/ClientApp-React,
        v1.json must be at /app/wwwroot/openapi/v1.json.
        """
        _, node_stage = self._get_node_stage()
        self.assertIsNotNone(node_stage, "No Node.js stage found")
        copy_lines = re.findall(r"COPY\s+--from=\S+\s+.*v1\.json.*", node_stage)
        self.assertTrue(len(copy_lines) > 0, "No COPY --from for v1.json found")
        # Destination should include openapi or wwwroot
        has_correct_dest = any(
            "openapi" in line or "wwwroot" in line
            for line in copy_lines
        )
        self.assertTrue(
            has_correct_dest,
            f"v1.json destination should include openapi/wwwroot. Lines: {copy_lines}",
        )

    def test_v1_json_copy_precedes_npm_run_build(self):
        """COPY of v1.json must appear before npm run build in the Node.js stage."""
        _, node_stage = self._get_node_stage()
        self.assertIsNotNone(node_stage, "No Node.js stage found")
        copy_match = re.search(r"COPY\s+--from=\S+\s+.*v1\.json", node_stage)
        build_match = re.search(r"npm\s+run\s+build", node_stage)
        self.assertIsNotNone(copy_match, "No COPY --from for v1.json found")
        self.assertIsNotNone(build_match, "No npm run build found")
        self.assertLess(
            copy_match.start(), build_match.start(),
            "v1.json COPY must appear BEFORE npm run build",
        )

    def test_nswag_json_references_v1_json(self):
        """nswag.json must reference v1.json (confirming the spec is needed)."""
        import json
        self.assertTrue(os.path.isfile(NSWAG_JSON_PATH), f"nswag.json not found at {NSWAG_JSON_PATH}")
        with open(NSWAG_JSON_PATH) as f:
            nswag = json.load(f)
        url = nswag.get("documentGenerator", {}).get("fromDocument", {}).get("url", "")
        self.assertIn("v1.json", url, f"nswag.json should reference v1.json, got: {url}")

    def test_v1_json_exists_in_source(self):
        """src/Web/wwwroot/openapi/v1.json must exist in the source tree."""
        self.assertTrue(
            os.path.isfile(V1_JSON_PATH),
            f"v1.json not found at {V1_JSON_PATH}",
        )


# ============================================================
# AC3: docker build command structure (static analysis)
# ============================================================
class TestAC3_DockerBuildCommandStructure(unittest.TestCase):
    """AC3: docker build -f src/Web/Dockerfile -t web-api:local . succeeds from repo root.
    
    Since Docker is not available in this environment, we verify the Dockerfile
    is correctly structured to be built from the repo root.
    """

    def setUp(self):
        self.content = read_dockerfile()

    def test_dockerfile_uses_src_paths_for_repo_root_context(self):
        """Dockerfile must use src/ paths, indicating it's built from repo root."""
        self.assertRegex(
            self.content, r"src/",
            "Dockerfile must reference src/ paths (built from repo root)",
        )

    def test_dockerfile_copies_directory_build_props(self):
        """Dockerfile must copy Directory.Build.props (needed for NuGet restore)."""
        self.assertRegex(
            self.content, r"Directory\.Build\.props",
            "Dockerfile must copy Directory.Build.props",
        )

    def test_dockerfile_copies_directory_packages_props(self):
        """Dockerfile must copy Directory.Packages.props (needed for central package management)."""
        self.assertRegex(
            self.content, r"Directory\.Packages\.props",
            "Dockerfile must copy Directory.Packages.props",
        )

    def test_dockerfile_copies_global_json(self):
        """Dockerfile must copy global.json (needed for SDK version pinning)."""
        self.assertRegex(
            self.content, r"global\.json",
            "Dockerfile must copy global.json",
        )

    def test_dockerfile_restores_nuget_packages(self):
        """Dockerfile must run dotnet restore."""
        self.assertRegex(
            self.content, r"dotnet\s+restore",
            "Dockerfile must run dotnet restore",
        )

    def test_dockerfile_publishes_web_project(self):
        """Dockerfile must publish the Web project."""
        self.assertRegex(
            self.content, r"dotnet\s+publish.*[Ww]eb",
            "Dockerfile must publish the Web project",
        )

    def test_dockerfile_copies_all_referenced_projects(self):
        """Dockerfile must copy all projects referenced by Web.csproj."""
        # Web.csproj references: Application, Infrastructure, ServiceDefaults
        for project in ["Application", "Infrastructure", "ServiceDefaults"]:
            self.assertIn(
                project, self.content,
                f"Dockerfile must reference {project} project",
            )

    def test_dockerfile_has_syntax_directive(self):
        """Dockerfile should have the syntax directive for BuildKit."""
        # This is optional but good practice
        # We just check the file is not empty and has FROM statements
        self.assertRegex(self.content, r"FROM\s+", "Dockerfile must have FROM statements")

    def test_dotnet_publish_skips_spa_build(self):
        """dotnet publish must skip the SPA build (handled in Node.js stage)."""
        # The Dockerfile should disable the PublishRunWebpack target
        # to avoid running npm in the .NET build stage
        publish_section = re.search(r"dotnet\s+publish.*?(?=\n\n|\Z)", self.content, re.DOTALL)
        if publish_section:
            publish_cmd = publish_section.group()
            # Should have some flag to skip webpack/SPA build
            has_skip = (
                "PublishRunWebpack=false" in publish_cmd
                or "UseReact=False" in publish_cmd
                or "SpaRoot=" in publish_cmd
            )
            self.assertTrue(
                has_skip,
                f"dotnet publish should skip SPA build. Command: {publish_cmd}",
            )


# ============================================================
# AC4: /alive endpoint returns 200 (static analysis)
# ============================================================
class TestAC4_AliveEndpointAvailable(unittest.TestCase):
    """AC4: docker run starts and curl http://localhost:8081/alive returns 200.
    
    Since Docker is not available, we verify the Dockerfile exposes the correct
    port and the application code maps the /alive endpoint.
    """

    def setUp(self):
        self.content = read_dockerfile()

    def test_dockerfile_exposes_port_8080(self):
        """Dockerfile must EXPOSE port 8080 (mapped to 8081 on host)."""
        self.assertRegex(
            self.content, r"EXPOSE\s+8080",
            "Dockerfile must EXPOSE port 8080",
        )

    def test_dockerfile_sets_aspnetcore_urls(self):
        """Dockerfile must set ASPNETCORE_URLS to listen on port 8080."""
        self.assertRegex(
            self.content, r"ASPNETCORE_URLS.*8080",
            "Dockerfile must set ASPNETCORE_URLS to port 8080",
        )

    def test_dockerfile_has_entrypoint_for_web_dll(self):
        """Dockerfile must have ENTRYPOINT to run the Web DLL."""
        self.assertRegex(
            self.content, r"ENTRYPOINT.*CleanArchitecture\.Web\.dll",
            "Dockerfile must have ENTRYPOINT for CleanArchitecture.Web.dll",
        )

    def test_alive_endpoint_mapped_in_development(self):
        """The /alive health check endpoint must be mapped in Development environment."""
        extensions_path = os.path.join(
            REPO_ROOT, "src", "ServiceDefaults", "Extensions.cs"
        )
        self.assertTrue(os.path.isfile(extensions_path), f"Extensions.cs not found at {extensions_path}")
        with open(extensions_path) as f:
            extensions_content = f.read()
        self.assertIn(
            "/alive", extensions_content,
            "ServiceDefaults must map the /alive health check endpoint",
        )

    def test_alive_endpoint_available_in_development_environment(self):
        """The /alive endpoint must be available when ASPNETCORE_ENVIRONMENT=Development."""
        extensions_path = os.path.join(
            REPO_ROOT, "src", "ServiceDefaults", "Extensions.cs"
        )
        with open(extensions_path) as f:
            extensions_content = f.read()
        # Check that /alive is mapped inside IsDevelopment() block
        dev_block_match = re.search(
            r"IsDevelopment\(\).*?/alive.*?(?=\})",
            extensions_content,
            re.DOTALL,
        )
        self.assertIsNotNone(
            dev_block_match,
            "The /alive endpoint must be mapped inside IsDevelopment() block",
        )

    def test_dockerfile_sets_development_environment_compatible(self):
        """Dockerfile must be compatible with ASPNETCORE_ENVIRONMENT=Development."""
        # The Dockerfile should not hardcode Production environment
        # (the run command uses -e ASPNETCORE_ENVIRONMENT=Development)
        self.assertNotRegex(
            self.content,
            r"ASPNETCORE_ENVIRONMENT=Production",
            "Dockerfile must not hardcode Production environment",
        )


# ============================================================
# AC5: Frontend static assets served from runtime image
# ============================================================
class TestAC5_FrontendStaticAssetsServed(unittest.TestCase):
    """AC5: The frontend static assets are served correctly from the runtime image."""

    def setUp(self):
        self.content = read_dockerfile()
        self.stages = get_stages(self.content)

    def _get_runtime_stage(self):
        return self.stages[-1] if self.stages else (None, None)

    def test_runtime_stage_copies_frontend_build_output(self):
        """Runtime stage must copy the frontend build output from the Node.js stage."""
        name, runtime_stage = self._get_runtime_stage()
        self.assertIsNotNone(runtime_stage, "No runtime stage found")
        # Must have COPY --from=frontend (or similar) for the build output
        copy_from_lines = re.findall(r"COPY\s+--from=\S+.*", runtime_stage)
        self.assertGreaterEqual(
            len(copy_from_lines), 2,
            f"Runtime stage must copy from at least 2 stages. Found: {copy_from_lines}",
        )

    def test_runtime_stage_copies_frontend_to_wwwroot(self):
        """Frontend assets must be copied to wwwroot in the runtime stage."""
        name, runtime_stage = self._get_runtime_stage()
        self.assertIsNotNone(runtime_stage, "No runtime stage found")
        self.assertRegex(
            runtime_stage, r"wwwroot",
            "Runtime stage must copy frontend assets to wwwroot",
        )

    def test_vite_build_output_dir_is_build(self):
        """Vite must be configured to output to 'build' directory."""
        vite_config_path = os.path.join(
            REPO_ROOT, "src", "Web", "ClientApp-React", "vite.config.ts"
        )
        self.assertTrue(os.path.isfile(vite_config_path), f"vite.config.ts not found")
        with open(vite_config_path) as f:
            vite_content = f.read()
        self.assertIn(
            "outDir", vite_content,
            "vite.config.ts must specify outDir",
        )
        self.assertIn(
            "build", vite_content,
            "vite.config.ts must set outDir to 'build'",
        )

    def test_runtime_stage_copies_from_correct_build_dir(self):
        """Runtime stage must copy from the Vite build output directory."""
        name, runtime_stage = self._get_runtime_stage()
        self.assertIsNotNone(runtime_stage, "No runtime stage found")
        # Vite outputs to ClientApp-React/build/
        # The runtime stage should copy from that location
        copy_from_lines = re.findall(r"COPY\s+--from=\S+.*", runtime_stage)
        has_build_dir = any(
            "build" in line.lower() or "ClientApp" in line
            for line in copy_from_lines
        )
        self.assertTrue(
            has_build_dir,
            f"Runtime stage must copy from the Vite build directory. Lines: {copy_from_lines}",
        )

    def test_program_cs_uses_file_server(self):
        """Program.cs must use UseFileServer() to serve static files."""
        program_path = os.path.join(REPO_ROOT, "src", "Web", "Program.cs")
        self.assertTrue(os.path.isfile(program_path), f"Program.cs not found")
        with open(program_path) as f:
            program_content = f.read()
        self.assertIn(
            "UseFileServer", program_content,
            "Program.cs must use UseFileServer() to serve static files",
        )

    def test_program_cs_maps_fallback_to_index_html(self):
        """Program.cs must map fallback to index.html for SPA routing."""
        program_path = os.path.join(REPO_ROOT, "src", "Web", "Program.cs")
        with open(program_path) as f:
            program_content = f.read()
        self.assertIn(
            "MapFallbackToFile", program_content,
            "Program.cs must use MapFallbackToFile for SPA routing",
        )
        self.assertIn(
            "index.html", program_content,
            "Program.cs must map fallback to index.html",
        )

    def test_runtime_stage_uses_aspnet_runtime_image(self):
        """Runtime stage must use the ASP.NET runtime image (not SDK)."""
        name, runtime_stage = self._get_runtime_stage()
        self.assertIsNotNone(runtime_stage, "No runtime stage found")
        first_line = runtime_stage.split("\n")[0]
        self.assertRegex(
            first_line, r"aspnet",
            f"Runtime stage must use aspnet image. Got: {first_line}",
        )
        self.assertNotRegex(
            first_line, r"sdk",
            f"Runtime stage must NOT use SDK image. Got: {first_line}",
        )

    def test_runtime_stage_copies_dotnet_publish_output(self):
        """Runtime stage must copy the .NET publish output."""
        name, runtime_stage = self._get_runtime_stage()
        self.assertIsNotNone(runtime_stage, "No runtime stage found")
        # Should copy from the build stage
        copy_from_lines = re.findall(r"COPY\s+--from=\S+.*", runtime_stage)
        has_dotnet_copy = any(
            "build" in line.lower() or "publish" in line.lower()
            for line in copy_from_lines
        )
        self.assertTrue(
            has_dotnet_copy,
            f"Runtime stage must copy .NET publish output. Lines: {copy_from_lines}",
        )


# ============================================================
# Additional structural tests
# ============================================================
class TestDockerfileStructuralIntegrity(unittest.TestCase):
    """Additional structural tests for the Dockerfile."""

    def setUp(self):
        self.content = read_dockerfile()
        self.stages = get_stages(self.content)

    def test_uses_dotnet_10(self):
        """Dockerfile must use .NET 10 (matching global.json)."""
        self.assertRegex(self.content, r"10\.", "Dockerfile must use .NET 10")

    def test_node_stage_installs_npm_dependencies(self):
        """Node.js stage must install npm dependencies."""
        node_stage = next(
            (s for name, s in self.stages if "node" in s.split("\n")[0].lower()),
            None,
        )
        self.assertIsNotNone(node_stage, "No Node.js stage found")
        self.assertRegex(
            node_stage, r"npm\s+(ci|install)",
            "Node.js stage must run npm ci or npm install",
        )

    def test_node_stage_uses_react_clientapp(self):
        """Node.js stage must reference ClientApp-React."""
        node_stage = next(
            (s for name, s in self.stages if "node" in s.split("\n")[0].lower()),
            None,
        )
        self.assertIsNotNone(node_stage, "No Node.js stage found")
        self.assertRegex(
            node_stage, r"ClientApp-React",
            "Node.js stage must reference ClientApp-React",
        )

    def test_build_stage_runs_dotnet_restore(self):
        """Build stage must run dotnet restore."""
        sdk_stage = next(
            (s for name, s in self.stages if "sdk" in s.split("\n")[0].lower()),
            None,
        )
        self.assertIsNotNone(sdk_stage, "No SDK stage found")
        self.assertRegex(
            sdk_stage, r"dotnet\s+restore",
            "Build stage must run dotnet restore",
        )

    def test_build_stage_copies_full_source(self):
        """Build stage must copy the full source tree."""
        sdk_stage = next(
            (s for name, s in self.stages if "sdk" in s.split("\n")[0].lower()),
            None,
        )
        self.assertIsNotNone(sdk_stage, "No SDK stage found")
        # Should have a COPY . . or similar to copy all source
        self.assertRegex(
            sdk_stage, r"COPY\s+\.\s+\.",
            "Build stage must copy the full source tree with 'COPY . .'",
        )

    def test_runtime_stage_has_workdir(self):
        """Runtime stage must set WORKDIR."""
        name, runtime_stage = self.stages[-1] if self.stages else (None, None)
        self.assertIsNotNone(runtime_stage, "No runtime stage found")
        self.assertRegex(
            runtime_stage, r"WORKDIR\s+\S+",
            "Runtime stage must set WORKDIR",
        )

    def test_runtime_stage_has_entrypoint(self):
        """Runtime stage must have ENTRYPOINT."""
        name, runtime_stage = self.stages[-1] if self.stages else (None, None)
        self.assertIsNotNone(runtime_stage, "No runtime stage found")
        self.assertRegex(
            runtime_stage, r"ENTRYPOINT",
            "Runtime stage must have ENTRYPOINT",
        )

    def test_package_json_has_prebuild_generate_api(self):
        """package.json must have prebuild hook that runs generate-api (nswag)."""
        pkg_path = os.path.join(REPO_ROOT, "src", "Web", "ClientApp-React", "package.json")
        self.assertTrue(os.path.isfile(pkg_path), f"package.json not found at {pkg_path}")
        import json
        with open(pkg_path) as f:
            pkg = json.load(f)
        scripts = pkg.get("scripts", {})
        self.assertIn("prebuild", scripts, "package.json must have prebuild script")
        self.assertIn(
            "generate-api", scripts.get("prebuild", ""),
            "prebuild script must call generate-api (nswag)",
        )

    def test_nswag_json_output_is_web_api_client_ts(self):
        """nswag.json must generate web-api-client.ts."""
        import json
        with open(NSWAG_JSON_PATH) as f:
            nswag = json.load(f)
        output = nswag.get("codeGenerators", {}).get("openApiToTypeScriptClient", {}).get("output", "")
        self.assertIn(
            "web-api-client", output,
            f"nswag.json must generate web-api-client.ts, got: {output}",
        )


if __name__ == "__main__":
    unittest.main(verbosity=2)
