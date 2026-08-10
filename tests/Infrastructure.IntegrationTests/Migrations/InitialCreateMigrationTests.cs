using System.IO;
using System.Linq;
using System.Reflection;
using CleanArchitecture.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CleanArchitecture.Infrastructure.IntegrationTests.Migrations;

[TestFixture]
public class InitialCreateMigrationTests
{
    private static readonly string MigrationsDirectory = Path.Combine(
        GetRepositoryRoot(),
        "src", "Infrastructure", "Data", "Migrations");

    [Test]
    public void MigrationsDirectory_ShouldExist()
    {
        Assert.That(Directory.Exists(MigrationsDirectory), Is.True,
            $"Migrations directory should exist at: {MigrationsDirectory}");
    }

    [Test]
    public void InitialCreate_MigrationFile_ShouldExist()
    {
        var files = Directory.GetFiles(MigrationsDirectory, "*_InitialCreate.cs");
        Assert.That(files, Is.Not.Empty,
            "Should have a migration file matching *_InitialCreate.cs");
    }

    [Test]
    public void InitialCreate_DesignerFile_ShouldExist()
    {
        var files = Directory.GetFiles(MigrationsDirectory, "*_InitialCreate.Designer.cs");
        Assert.That(files, Is.Not.Empty,
            "Should have a designer file matching *_InitialCreate.Designer.cs");
    }

    [Test]
    public void ApplicationDbContextModelSnapshot_ShouldExist()
    {
        var snapshotFile = Path.Combine(MigrationsDirectory, "ApplicationDbContextModelSnapshot.cs");
        Assert.That(File.Exists(snapshotFile), Is.True,
            "ApplicationDbContextModelSnapshot.cs should exist");
    }

    [Test]
    public void InitialCreate_MigrationFile_ShouldContainTodoListsTable()
    {
        var migrationFile = Directory.GetFiles(MigrationsDirectory, "*_InitialCreate.cs").First();
        var content = File.ReadAllText(migrationFile);
        Assert.That(content, Does.Contain("TodoLists"),
            "Migration should create the TodoLists table");
    }

    [Test]
    public void InitialCreate_MigrationFile_ShouldContainTodoItemsTable()
    {
        var migrationFile = Directory.GetFiles(MigrationsDirectory, "*_InitialCreate.cs").First();
        var content = File.ReadAllText(migrationFile);
        Assert.That(content, Does.Contain("TodoItems"),
            "Migration should create the TodoItems table");
    }

    [Test]
    public void InitialCreate_MigrationFile_ShouldContainAspNetUsersTable()
    {
        var migrationFile = Directory.GetFiles(MigrationsDirectory, "*_InitialCreate.cs").First();
        var content = File.ReadAllText(migrationFile);
        Assert.That(content, Does.Contain("AspNetUsers"),
            "Migration should create the ASP.NET Identity AspNetUsers table");
    }

    [Test]
    public void InitialCreate_MigrationFile_ShouldContainAspNetRolesTable()
    {
        var migrationFile = Directory.GetFiles(MigrationsDirectory, "*_InitialCreate.cs").First();
        var content = File.ReadAllText(migrationFile);
        Assert.That(content, Does.Contain("AspNetRoles"),
            "Migration should create the ASP.NET Identity AspNetRoles table");
    }

    [Test]
    public void InitialCreate_MigrationFile_ShouldContainAspNetUserRolesTable()
    {
        var migrationFile = Directory.GetFiles(MigrationsDirectory, "*_InitialCreate.cs").First();
        var content = File.ReadAllText(migrationFile);
        Assert.That(content, Does.Contain("AspNetUserRoles"),
            "Migration should create the ASP.NET Identity AspNetUserRoles table");
    }

    [Test]
    public void InitialCreate_MigrationFile_ShouldContainAspNetUserClaimsTable()
    {
        var migrationFile = Directory.GetFiles(MigrationsDirectory, "*_InitialCreate.cs").First();
        var content = File.ReadAllText(migrationFile);
        Assert.That(content, Does.Contain("AspNetUserClaims"),
            "Migration should create the ASP.NET Identity AspNetUserClaims table");
    }

    [Test]
    public void InitialCreate_MigrationFile_ShouldContainAspNetRoleClaimsTable()
    {
        var migrationFile = Directory.GetFiles(MigrationsDirectory, "*_InitialCreate.cs").First();
        var content = File.ReadAllText(migrationFile);
        Assert.That(content, Does.Contain("AspNetRoleClaims"),
            "Migration should create the ASP.NET Identity AspNetRoleClaims table");
    }

    [Test]
    public void InitialCreate_MigrationFile_ShouldContainAspNetUserLoginsTable()
    {
        var migrationFile = Directory.GetFiles(MigrationsDirectory, "*_InitialCreate.cs").First();
        var content = File.ReadAllText(migrationFile);
        Assert.That(content, Does.Contain("AspNetUserLogins"),
            "Migration should create the ASP.NET Identity AspNetUserLogins table");
    }

    [Test]
    public void InitialCreate_MigrationFile_ShouldContainAspNetUserTokensTable()
    {
        var migrationFile = Directory.GetFiles(MigrationsDirectory, "*_InitialCreate.cs").First();
        var content = File.ReadAllText(migrationFile);
        Assert.That(content, Does.Contain("AspNetUserTokens"),
            "Migration should create the ASP.NET Identity AspNetUserTokens table");
    }

    [Test]
    public void InitialCreate_MigrationFile_ShouldHaveDownMethod()
    {
        var migrationFile = Directory.GetFiles(MigrationsDirectory, "*_InitialCreate.cs").First();
        var content = File.ReadAllText(migrationFile);
        Assert.That(content, Does.Contain("protected override void Down("),
            "Migration should have a Down method for rollback");
    }

    [Test]
    public void InitialCreate_MigrationFile_ShouldHaveUpMethod()
    {
        var migrationFile = Directory.GetFiles(MigrationsDirectory, "*_InitialCreate.cs").First();
        var content = File.ReadAllText(migrationFile);
        Assert.That(content, Does.Contain("protected override void Up("),
            "Migration should have an Up method");
    }

    [Test]
    public void ApplicationDbContextModelSnapshot_ShouldContainTodoListsEntity()
    {
        var snapshotFile = Path.Combine(MigrationsDirectory, "ApplicationDbContextModelSnapshot.cs");
        var content = File.ReadAllText(snapshotFile);
        Assert.That(content, Does.Contain("TodoList"),
            "Model snapshot should contain TodoList entity");
    }

    [Test]
    public void ApplicationDbContextModelSnapshot_ShouldContainTodoItemsEntity()
    {
        var snapshotFile = Path.Combine(MigrationsDirectory, "ApplicationDbContextModelSnapshot.cs");
        var content = File.ReadAllText(snapshotFile);
        Assert.That(content, Does.Contain("TodoItem"),
            "Model snapshot should contain TodoItem entity");
    }

    [Test]
    public void ApplicationDbContextModelSnapshot_ShouldContainIdentityEntities()
    {
        var snapshotFile = Path.Combine(MigrationsDirectory, "ApplicationDbContextModelSnapshot.cs");
        var content = File.ReadAllText(snapshotFile);
        Assert.That(content, Does.Contain("ApplicationUser"),
            "Model snapshot should contain ApplicationUser (Identity) entity");
    }

    [Test]
    public void MigrationAssembly_ShouldContainInitialCreateMigration()
    {
        // Verify the migration is registered in the assembly
        var assembly = typeof(ApplicationDbContext).Assembly;
        var migrationType = assembly.GetTypes()
            .FirstOrDefault(t => t.Name == "InitialCreate" && 
                                  typeof(Migration).IsAssignableFrom(t));
        
        Assert.That(migrationType, Is.Not.Null,
            "The Infrastructure assembly should contain an InitialCreate migration class");
    }

    [Test]
    public void MigrationAssembly_ShouldContainModelSnapshot()
    {
        // Verify the model snapshot is registered in the assembly
        var assembly = typeof(ApplicationDbContext).Assembly;
        var snapshotType = assembly.GetTypes()
            .FirstOrDefault(t => t.Name == "ApplicationDbContextModelSnapshot" && 
                                  typeof(ModelSnapshot).IsAssignableFrom(t));
        
        Assert.That(snapshotType, Is.Not.Null,
            "The Infrastructure assembly should contain an ApplicationDbContextModelSnapshot class");
    }

    private static string GetRepositoryRoot()
    {
        // Walk up from the test assembly location to find the repo root
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "CleanArchitecture.slnx")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? throw new DirectoryNotFoundException("Could not find repository root");
    }
}
