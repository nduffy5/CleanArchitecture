using System.IO;
using NUnit.Framework;

namespace CleanArchitecture.AppHost.ConfigurationTests;

/// <summary>
/// Tests that verify the AppHost Program.cs meets the acceptance criteria
/// for local development orchestration without Azure-specific builders.
/// </summary>
[TestFixture]
public class AppHostProgramTests
{
    private static readonly string RepoRoot = GetRepoRoot();
    private static readonly string ProgramCsPath = Path.Combine(RepoRoot, "src", "AppHost", "Program.cs");
    private static readonly string ExtensionsCsPath = Path.Combine(RepoRoot, "src", "AppHost", "Extensions.cs");
    private static readonly string AppHostCsprojPath = Path.Combine(RepoRoot, "src", "AppHost", "AppHost.csproj");
    private static readonly string TodoListServiceCsprojPath = Path.Combine(RepoRoot, "src", "TodoListService", "TodoListService.csproj");

    private string _programContent = string.Empty;
    private string _csprojContent = string.Empty;
    private string _extensionsContent = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _programContent = File.ReadAllText(ProgramCsPath);
        _csprojContent = File.ReadAllText(AppHostCsprojPath);
        _extensionsContent = File.ReadAllText(ExtensionsCsPath);
    }

    // ── Acceptance Criteria: Azure-specific builders removed ──────────────────

    [Test]
    public void Program_DoesNotContain_AddAzureContainerAppEnvironment()
    {
        Assert.That(_programContent, Does.Not.Contain("AddAzureContainerAppEnvironment"),
            "Program.cs must not call AddAzureContainerAppEnvironment");
    }

    [Test]
    public void Program_DoesNotContain_AddAzurePostgresFlexibleServer()
    {
        Assert.That(_programContent, Does.Not.Contain("AddAzurePostgresFlexibleServer"),
            "Program.cs must not call AddAzurePostgresFlexibleServer");
    }

    [Test]
    public void Program_DoesNotContain_AddAzureSqlServer()
    {
        Assert.That(_programContent, Does.Not.Contain("AddAzureSqlServer"),
            "Program.cs must not call AddAzureSqlServer");
    }

    // ── Acceptance Criteria: TodoListService added ────────────────────────────

    [Test]
    public void Program_Contains_AddProject_TodoListService()
    {
        Assert.That(_programContent, Does.Contain("AddProject<Projects.TodoListService>"),
            "Program.cs must add TodoListService as a managed project");
    }

    [Test]
    public void Program_Contains_TodoListService_ResourceName()
    {
        Assert.That(_programContent, Does.Contain("\"todolist-service\""),
            "Program.cs must register TodoListService with name 'todolist-service'");
    }

    // ── Acceptance Criteria: Web project references TodoListService ───────────

    [Test]
    public void Program_Web_HasWithReference_TodoListService()
    {
        Assert.That(_programContent, Does.Contain("WithReference(todoListService)"),
            "The Web project must have .WithReference(todoListService) so Aspire injects the service URL");
    }

    // ── Acceptance Criteria: Local PostgreSQL container for TodoListService ───

    [Test]
    public void Program_Contains_AddPostgres_TodoListDb()
    {
        Assert.That(_programContent, Does.Contain("AddPostgres(\"todolist-db\")"),
            "Program.cs must add a local PostgreSQL container named 'todolist-db' for TodoListService");
    }

    // ── Acceptance Criteria: AppHost.csproj does not reference Azure packages ─

    [Test]
    public void Csproj_DoesNotContain_AzureAppContainers_Package()
    {
        Assert.That(_csprojContent, Does.Not.Contain("Aspire.Hosting.Azure.AppContainers"),
            "AppHost.csproj must not reference Aspire.Hosting.Azure.AppContainers");
    }

    [Test]
    public void Csproj_DoesNotContain_AzurePostgreSQL_Package()
    {
        Assert.That(_csprojContent, Does.Not.Contain("Aspire.Hosting.Azure.PostgreSQL"),
            "AppHost.csproj must not reference Aspire.Hosting.Azure.PostgreSQL");
    }

    [Test]
    public void Csproj_DoesNotContain_AzureSql_Package()
    {
        Assert.That(_csprojContent, Does.Not.Contain("Aspire.Hosting.Azure.Sql"),
            "AppHost.csproj must not reference Aspire.Hosting.Azure.Sql");
    }

    // ── Acceptance Criteria: AppHost.csproj references local PostgreSQL ───────

    [Test]
    public void Csproj_Contains_AspireHostingPostgreSQL_Package()
    {
        Assert.That(_csprojContent, Does.Contain("Aspire.Hosting.PostgreSQL"),
            "AppHost.csproj must reference Aspire.Hosting.PostgreSQL for local development");
    }

    // ── Acceptance Criteria: TodoListService project exists ──────────────────

    [Test]
    public void TodoListService_Project_Exists()
    {
        Assert.That(File.Exists(TodoListServiceCsprojPath), Is.True,
            $"TodoListService.csproj must exist at {TodoListServiceCsprojPath}");
    }

    [Test]
    public void Csproj_References_TodoListService_Project()
    {
        Assert.That(_csprojContent, Does.Contain("TodoListService"),
            "AppHost.csproj must have a ProjectReference to TodoListService");
    }

    // ── Acceptance Criteria: Extensions.cs has no Azure-specific helpers ──────

    [Test]
    public void Extensions_DoesNotContain_Azure_References()
    {
        Assert.That(_extensionsContent, Does.Not.Contain("Azure"),
            "Extensions.cs must not contain Azure-specific helper methods");
    }

    private static string GetRepoRoot()
    {
        // Walk up from the test assembly location to find the repo root
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "CleanArchitecture.slnx")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Could not find repo root (CleanArchitecture.slnx not found)");
    }
}
