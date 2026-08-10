using NUnit.Framework;
using Shouldly;

namespace TodoListService.Tests;

/// <summary>
/// TDD tests that verify the EF Core InitialCreate migration acceptance criteria.
/// These tests check the file system for the presence and correctness of migration files.
/// </summary>
[TestFixture]
public class MigrationTests
{
    private static readonly string RepoRoot = FindRepoRoot();

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "CleanArchitecture.slnx")))
                return dir.FullName;
            dir = dir.Parent;
        }
        return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
    }

    private static string RepoPath(params string[] parts) =>
        Path.Combine([RepoRoot, .. parts]);

    private static readonly string MigrationsDir =
        RepoPath("src", "TodoListService", "Infrastructure", "Data", "Migrations");

    [Test]
    public void MigrationsDirectory_Exists()
    {
        Directory.Exists(MigrationsDir).ShouldBeTrue(
            $"Expected Migrations directory at {MigrationsDir}");
    }

    [Test]
    public void InitialCreate_MigrationFile_Exists()
    {
        Directory.Exists(MigrationsDir).ShouldBeTrue(
            $"Migrations directory not found at {MigrationsDir}");

        var files = Directory.GetFiles(MigrationsDir, "*_InitialCreate.cs");
        files.Length.ShouldBe(1,
            $"Expected exactly one *_InitialCreate.cs file in {MigrationsDir}, found: {files.Length}");
    }

    [Test]
    public void InitialCreate_DesignerFile_Exists()
    {
        Directory.Exists(MigrationsDir).ShouldBeTrue(
            $"Migrations directory not found at {MigrationsDir}");

        var files = Directory.GetFiles(MigrationsDir, "*_InitialCreate.Designer.cs");
        files.Length.ShouldBe(1,
            $"Expected exactly one *_InitialCreate.Designer.cs file in {MigrationsDir}, found: {files.Length}");
    }

    [Test]
    public void ModelSnapshot_Exists()
    {
        Directory.Exists(MigrationsDir).ShouldBeTrue(
            $"Migrations directory not found at {MigrationsDir}");

        var snapshotPath = Path.Combine(MigrationsDir, "TodoListDbContextModelSnapshot.cs");
        File.Exists(snapshotPath).ShouldBeTrue(
            $"Expected TodoListDbContextModelSnapshot.cs at {snapshotPath}");
    }

    [Test]
    public void InitialCreate_UpMethod_CreatesTodoListsTable()
    {
        Directory.Exists(MigrationsDir).ShouldBeTrue(
            $"Migrations directory not found at {MigrationsDir}");

        var files = Directory.GetFiles(MigrationsDir, "*_InitialCreate.cs");
        files.Length.ShouldBe(1, "Expected exactly one *_InitialCreate.cs file");

        var content = File.ReadAllText(files[0]);
        content.ShouldContain("TodoLists", Case.Sensitive,
            "Up() method should create the TodoLists table");
        content.ShouldContain("migrationBuilder.CreateTable", Case.Sensitive,
            "Up() method should call CreateTable");
    }

    [Test]
    public void InitialCreate_DoesNotContain_IdentityTables()
    {
        Directory.Exists(MigrationsDir).ShouldBeTrue(
            $"Migrations directory not found at {MigrationsDir}");

        var files = Directory.GetFiles(MigrationsDir, "*_InitialCreate.cs");
        files.Length.ShouldBe(1, "Expected exactly one *_InitialCreate.cs file");

        var content = File.ReadAllText(files[0]);
        content.Contains("AspNetUsers").ShouldBeFalse(
            "Migration should NOT include Identity tables (AspNetUsers)");
        content.Contains("AspNetRoles").ShouldBeFalse(
            "Migration should NOT include Identity tables (AspNetRoles)");
    }

    [Test]
    public void InitialCreate_DoesNotContain_TodoItemsTable()
    {
        Directory.Exists(MigrationsDir).ShouldBeTrue(
            $"Migrations directory not found at {MigrationsDir}");

        var files = Directory.GetFiles(MigrationsDir, "*_InitialCreate.cs");
        files.Length.ShouldBe(1, "Expected exactly one *_InitialCreate.cs file");

        var content = File.ReadAllText(files[0]);
        content.Contains("\"TodoItems\"").ShouldBeFalse(
            "Migration should NOT include TodoItems table");
    }

    [Test]
    public void InitialCreate_UpMethod_CreatesTodoLists_WithExpectedColumns()
    {
        Directory.Exists(MigrationsDir).ShouldBeTrue(
            $"Migrations directory not found at {MigrationsDir}");

        var files = Directory.GetFiles(MigrationsDir, "*_InitialCreate.cs");
        files.Length.ShouldBe(1, "Expected exactly one *_InitialCreate.cs file");

        var content = File.ReadAllText(files[0]);

        // The TodoList entity has: Id, Title, Colour, Created, CreatedBy, LastModified, LastModifiedBy
        // EF Core generates property initializer syntax: Id = table.Column<int>(...)
        content.ShouldContain("Id", Case.Sensitive, "TodoLists table should have Id column");
        content.ShouldContain("Title", Case.Sensitive, "TodoLists table should have Title column");
    }

    [Test]
    public void ModelSnapshot_References_TodoListDbContext()
    {
        Directory.Exists(MigrationsDir).ShouldBeTrue(
            $"Migrations directory not found at {MigrationsDir}");

        var snapshotPath = Path.Combine(MigrationsDir, "TodoListDbContextModelSnapshot.cs");
        File.Exists(snapshotPath).ShouldBeTrue(
            $"Snapshot file not found at {snapshotPath}");

        var content = File.ReadAllText(snapshotPath);
        content.ShouldContain("TodoListDbContext", Case.Sensitive,
            "Snapshot should reference TodoListDbContext");
    }

    [Test]
    public void DesignerFile_References_InitialCreate()
    {
        Directory.Exists(MigrationsDir).ShouldBeTrue(
            $"Migrations directory not found at {MigrationsDir}");

        var files = Directory.GetFiles(MigrationsDir, "*_InitialCreate.Designer.cs");
        files.Length.ShouldBe(1, "Expected exactly one Designer file");

        var content = File.ReadAllText(files[0]);
        content.ShouldContain("InitialCreate", Case.Sensitive,
            "Designer file should reference InitialCreate migration");
    }
}
