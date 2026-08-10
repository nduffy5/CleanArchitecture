using NUnit.Framework;
using Shouldly;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace TodoListService.Tests;

/// <summary>
/// Verification tests for the EF Core InitialCreate migration acceptance criteria.
/// </summary>
[TestFixture]
public class MigrationVerificationTests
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

    // ─── Criterion 1: Directory and all three required files exist ───────────

    [Test]
    public void Criterion1a_MigrationsDirectory_Exists()
    {
        Directory.Exists(MigrationsDir).ShouldBeTrue(
            $"Migrations directory must exist at: {MigrationsDir}");
    }

    [Test]
    public void Criterion1b_InitialCreate_MigrationFile_Exists_WithTimestampPrefix()
    {
        Directory.Exists(MigrationsDir).ShouldBeTrue($"Migrations dir not found: {MigrationsDir}");

        var files = Directory.GetFiles(MigrationsDir, "*_InitialCreate.cs")
            .Where(f => !f.EndsWith(".Designer.cs"))
            .ToArray();

        files.Length.ShouldBe(1,
            $"Expected exactly one *_InitialCreate.cs (non-designer) file. Found: {files.Length}");

        // Verify the timestamp prefix is a valid 14-digit timestamp (yyyyMMddHHmmss)
        var fileName = Path.GetFileNameWithoutExtension(files[0]);
        var match = Regex.Match(fileName, @"^(\d{14})_InitialCreate$");
        match.Success.ShouldBeTrue(
            $"Migration file name '{fileName}' should match pattern <timestamp>_InitialCreate");
    }

    [Test]
    public void Criterion1c_InitialCreate_DesignerFile_Exists()
    {
        Directory.Exists(MigrationsDir).ShouldBeTrue($"Migrations dir not found: {MigrationsDir}");

        var files = Directory.GetFiles(MigrationsDir, "*_InitialCreate.Designer.cs");
        files.Length.ShouldBe(1,
            $"Expected exactly one *_InitialCreate.Designer.cs file. Found: {files.Length}");
    }

    [Test]
    public void Criterion1d_TodoListDbContextModelSnapshot_Exists()
    {
        Directory.Exists(MigrationsDir).ShouldBeTrue($"Migrations dir not found: {MigrationsDir}");

        var snapshotPath = Path.Combine(MigrationsDir, "TodoListDbContextModelSnapshot.cs");
        File.Exists(snapshotPath).ShouldBeTrue(
            $"TodoListDbContextModelSnapshot.cs must exist at: {snapshotPath}");
    }

    // ─── Criterion 2: dotnet ef migrations list lists InitialCreate ──────────

    [Test]
    public void Criterion2_DotnetEf_MigrationsList_Contains_InitialCreate()
    {
        // Find dotnet executable
        var dotnetPath = FindDotnetExecutable();
        if (dotnetPath == null)
        {
            Assert.Ignore("dotnet executable not found; skipping dotnet ef migrations list test.");
            return;
        }

        // Find dotnet-ef tool
        var dotnetEfPath = FindDotnetEfTool();
        if (dotnetEfPath == null)
        {
            Assert.Ignore("dotnet-ef tool not found; skipping dotnet ef migrations list test.");
            return;
        }

        var projectPath = RepoPath("src", "TodoListService");

        // dotnet-ef is a native binary; invoke it directly with DOTNET_ROOT set
        var psi = new ProcessStartInfo
        {
            FileName = dotnetEfPath,
            Arguments = $"migrations list --project \"{projectPath}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            WorkingDirectory = RepoRoot,
        };

        // Set DOTNET_ROOT so dotnet-ef can find the runtime
        psi.Environment["DOTNET_ROOT"] = Path.GetDirectoryName(dotnetPath)!;
        psi.Environment["PATH"] = $"{Path.GetDirectoryName(dotnetPath)}:{Environment.GetEnvironmentVariable("PATH")}";

        using var process = Process.Start(psi)!;
        var stdout = process.StandardOutput.ReadToEnd();
        var stderr = process.StandardError.ReadToEnd();
        process.WaitForExit(120_000);

        var combined = stdout + "\n" + stderr;

        // The output should contain "InitialCreate" regardless of DB connectivity
        combined.ShouldContain("InitialCreate", Case.Sensitive,
            $"'dotnet ef migrations list' output should contain 'InitialCreate'.\nOutput:\n{combined}");
    }

    // ─── Criterion 3: Migration creates TodoLists table (content check) ──────

    [Test]
    public void Criterion3_Migration_Up_Creates_TodoLists_Table()
    {
        var files = Directory.GetFiles(MigrationsDir, "*_InitialCreate.cs")
            .Where(f => !f.EndsWith(".Designer.cs"))
            .ToArray();
        files.Length.ShouldBe(1, "Expected exactly one *_InitialCreate.cs file");

        var content = File.ReadAllText(files[0]);

        // Must call CreateTable with name "TodoLists"
        content.ShouldContain("CreateTable", Case.Sensitive,
            "Up() must call migrationBuilder.CreateTable");
        content.ShouldContain("\"TodoLists\"", Case.Sensitive,
            "CreateTable must target the 'TodoLists' table");

        // Down() must drop the table
        content.ShouldContain("DropTable", Case.Sensitive,
            "Down() must call migrationBuilder.DropTable");
    }

    [Test]
    public void Criterion3_Migration_TodoLists_Has_Expected_Columns()
    {
        var files = Directory.GetFiles(MigrationsDir, "*_InitialCreate.cs")
            .Where(f => !f.EndsWith(".Designer.cs"))
            .ToArray();
        files.Length.ShouldBe(1, "Expected exactly one *_InitialCreate.cs file");

        var content = File.ReadAllText(files[0]);

        // Verify key columns are present
        content.ShouldContain("Id", Case.Sensitive, "TodoLists should have Id column");
        content.ShouldContain("Title", Case.Sensitive, "TodoLists should have Title column");
        content.ShouldContain("Colour", Case.Sensitive, "TodoLists should have Colour column");
        content.ShouldContain("Created", Case.Sensitive, "TodoLists should have Created column");
        content.ShouldContain("LastModified", Case.Sensitive, "TodoLists should have LastModified column");
    }

    // ─── Criterion 4: No Identity or TodoItems tables ────────────────────────

    [Test]
    public void Criterion4a_Migration_DoesNotContain_IdentityTables()
    {
        var files = Directory.GetFiles(MigrationsDir, "*_InitialCreate.cs")
            .Where(f => !f.EndsWith(".Designer.cs"))
            .ToArray();
        files.Length.ShouldBe(1, "Expected exactly one *_InitialCreate.cs file");

        var content = File.ReadAllText(files[0]);

        content.Contains("AspNetUsers").ShouldBeFalse(
            "Migration must NOT include Identity table 'AspNetUsers'");
        content.Contains("AspNetRoles").ShouldBeFalse(
            "Migration must NOT include Identity table 'AspNetRoles'");
        content.Contains("AspNetUserClaims").ShouldBeFalse(
            "Migration must NOT include Identity table 'AspNetUserClaims'");
        content.Contains("AspNetRoleClaims").ShouldBeFalse(
            "Migration must NOT include Identity table 'AspNetRoleClaims'");
        content.Contains("AspNetUserLogins").ShouldBeFalse(
            "Migration must NOT include Identity table 'AspNetUserLogins'");
        content.Contains("AspNetUserRoles").ShouldBeFalse(
            "Migration must NOT include Identity table 'AspNetUserRoles'");
        content.Contains("AspNetUserTokens").ShouldBeFalse(
            "Migration must NOT include Identity table 'AspNetUserTokens'");
    }

    [Test]
    public void Criterion4b_Migration_DoesNotContain_TodoItemsTable()
    {
        var files = Directory.GetFiles(MigrationsDir, "*_InitialCreate.cs")
            .Where(f => !f.EndsWith(".Designer.cs"))
            .ToArray();
        files.Length.ShouldBe(1, "Expected exactly one *_InitialCreate.cs file");

        var content = File.ReadAllText(files[0]);

        content.Contains("\"TodoItems\"").ShouldBeFalse(
            "Migration must NOT include 'TodoItems' table");
        content.Contains("TodoItems").ShouldBeFalse(
            "Migration must NOT reference 'TodoItems' at all");
    }

    [Test]
    public void Criterion4c_Snapshot_DoesNotContain_IdentityOrTodoItemsTables()
    {
        var snapshotPath = Path.Combine(MigrationsDir, "TodoListDbContextModelSnapshot.cs");
        File.Exists(snapshotPath).ShouldBeTrue($"Snapshot not found at {snapshotPath}");

        var content = File.ReadAllText(snapshotPath);

        content.Contains("AspNetUsers").ShouldBeFalse("Snapshot must NOT include Identity tables");
        content.Contains("TodoItems").ShouldBeFalse("Snapshot must NOT include TodoItems table");
    }

    [Test]
    public void Criterion4d_Only_TodoLists_Table_In_Migration()
    {
        var files = Directory.GetFiles(MigrationsDir, "*_InitialCreate.cs")
            .Where(f => !f.EndsWith(".Designer.cs"))
            .ToArray();
        files.Length.ShouldBe(1, "Expected exactly one *_InitialCreate.cs file");

        var content = File.ReadAllText(files[0]);

        // Count CreateTable calls - should be exactly 1 (for TodoLists)
        var createTableCount = Regex.Matches(content, @"migrationBuilder\.CreateTable").Count;
        createTableCount.ShouldBe(1,
            "Migration should create exactly one table (TodoLists)");
    }

    // ─── Helper methods ──────────────────────────────────────────────────────

    private static string? FindDotnetExecutable()
    {
        foreach (var candidate in new[] { "/tmp/dotnet/dotnet", "/tmp/dotnet_bin/dotnet", "/tmp/bin/dotnet" })
        {
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }

    private static string? FindDotnetEfTool()
    {
        foreach (var candidate in new[] { "/tmp/.dotnet/tools/dotnet-ef" })
        {
            if (File.Exists(candidate)) return candidate;
        }
        return null;
    }
}
