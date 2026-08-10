using NUnit.Framework;
using Shouldly;

namespace TodoListService.Tests;

/// <summary>
/// TDD tests that verify the TodoListService project scaffold acceptance criteria.
/// These tests check the file system and project structure rather than runtime behaviour,
/// so they can run without building the new project first.
/// </summary>
[TestFixture]
public class ScaffoldTests
{
    // Resolve the repo root by walking up from the test assembly location.
    // The test assembly lives at  artifacts/bin/TodoListService.Tests/debug/
    // so we walk up four levels to reach the repo root.
    private static readonly string RepoRoot = FindRepoRoot();

    private static string FindRepoRoot()
    {
        // Walk up from the current directory until we find CleanArchitecture.slnx
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "CleanArchitecture.slnx")))
                return dir.FullName;
            dir = dir.Parent;
        }
        // Fallback: 4 levels up from artifacts/bin/ProjectName/debug/
        return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
    }

    private static string RepoPath(params string[] parts) =>
        Path.Combine([RepoRoot, .. parts]);

    [Test]
    public void Csproj_Exists()
    {
        var path = RepoPath("src", "TodoListService", "TodoListService.csproj");
        File.Exists(path).ShouldBeTrue($"Expected csproj at {path}");
    }

    [Test]
    public void Csproj_TargetsNet10()
    {
        var path = RepoPath("src", "TodoListService", "TodoListService.csproj");
        File.Exists(path).ShouldBeTrue($"csproj not found at {path}");
        var content = File.ReadAllText(path);
        content.ShouldContain("net10.0", Case.Sensitive);
    }

    [Test]
    public void Csproj_ReferencesServiceDefaults()
    {
        var path = RepoPath("src", "TodoListService", "TodoListService.csproj");
        File.Exists(path).ShouldBeTrue($"csproj not found at {path}");
        var content = File.ReadAllText(path);
        content.ShouldContain("ServiceDefaults.csproj", Case.Sensitive);
    }

    [Test]
    public void Csproj_ReferencesShared()
    {
        var path = RepoPath("src", "TodoListService", "TodoListService.csproj");
        File.Exists(path).ShouldBeTrue($"csproj not found at {path}");
        var content = File.ReadAllText(path);
        content.ShouldContain("Shared.csproj", Case.Sensitive);
    }

    [Test]
    public void ProgramCs_Exists()
    {
        var path = RepoPath("src", "TodoListService", "Program.cs");
        File.Exists(path).ShouldBeTrue($"Expected Program.cs at {path}");
    }

    [Test]
    public void ProgramCs_CallsAddServiceDefaults()
    {
        var path = RepoPath("src", "TodoListService", "Program.cs");
        File.Exists(path).ShouldBeTrue($"Program.cs not found at {path}");
        var content = File.ReadAllText(path);
        content.ShouldContain("AddServiceDefaults", Case.Sensitive);
    }

    [Test]
    public void ProgramCs_CallsMapDefaultEndpoints()
    {
        var path = RepoPath("src", "TodoListService", "Program.cs");
        File.Exists(path).ShouldBeTrue($"Program.cs not found at {path}");
        var content = File.ReadAllText(path);
        content.ShouldContain("MapDefaultEndpoints", Case.Sensitive);
    }

    [Test]
    public void DomainFolder_Exists()
    {
        var path = RepoPath("src", "TodoListService", "Domain");
        Directory.Exists(path).ShouldBeTrue($"Expected Domain folder at {path}");
    }

    [Test]
    public void ApplicationFolder_Exists()
    {
        var path = RepoPath("src", "TodoListService", "Application");
        Directory.Exists(path).ShouldBeTrue($"Expected Application folder at {path}");
    }

    [Test]
    public void InfrastructureFolder_Exists()
    {
        var path = RepoPath("src", "TodoListService", "Infrastructure");
        Directory.Exists(path).ShouldBeTrue($"Expected Infrastructure folder at {path}");
    }

    [Test]
    public void EndpointsFolder_Exists()
    {
        var path = RepoPath("src", "TodoListService", "Endpoints");
        Directory.Exists(path).ShouldBeTrue($"Expected Endpoints folder at {path}");
    }

    [Test]
    public void Solution_ContainsTodoListService()
    {
        var path = RepoPath("CleanArchitecture.slnx");
        File.Exists(path).ShouldBeTrue($"Solution file not found at {path}");
        var content = File.ReadAllText(path);
        content.ShouldContain("TodoListService", Case.Sensitive);
    }
}
