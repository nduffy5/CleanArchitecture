using System.Reflection;
using CleanArchitecture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using TodoListService.Infrastructure.Data.Configurations;

namespace TodoListService.Tests.Infrastructure.Data.Configurations;

[TestFixture]
public class TodoListConfigurationTests
{
    [Test]
    public void TodoListConfiguration_ShouldExist()
    {
        // Arrange & Act
        var type = typeof(TodoListConfiguration);

        // Assert
        Assert.That(type, Is.Not.Null, "TodoListConfiguration class should exist");
    }

    [Test]
    public void TodoListConfiguration_ShouldImplement_IEntityTypeConfiguration()
    {
        // Arrange & Act
        var interfaceType = typeof(IEntityTypeConfiguration<TodoList>);
        var implementsInterface = interfaceType.IsAssignableFrom(typeof(TodoListConfiguration));

        // Assert
        Assert.That(implementsInterface, Is.True,
            "TodoListConfiguration should implement IEntityTypeConfiguration<TodoList>");
    }

    [Test]
    public void TodoListConfiguration_ShouldConfigure_TitleWithMaxLength200()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<TodoListDbContextForTest>()
            .UseInMemoryDatabase("ConfigTestDb_" + Guid.NewGuid())
            .Options;

        // Act
        using var context = new TodoListDbContextForTest(options);
        var entityType = context.Model.FindEntityType(typeof(TodoList));
        var titleProperty = entityType?.FindProperty("Title");

        // Assert
        Assert.That(titleProperty, Is.Not.Null, "Title property should be configured");
        Assert.That(titleProperty!.GetMaxLength(), Is.EqualTo(200),
            "Title should have MaxLength of 200");
    }

    [Test]
    public void TodoListConfiguration_ShouldConfigure_TitleAsRequired()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<TodoListDbContextForTest>()
            .UseInMemoryDatabase("ConfigTestDb_Required_" + Guid.NewGuid())
            .Options;

        // Act
        using var context = new TodoListDbContextForTest(options);
        var entityType = context.Model.FindEntityType(typeof(TodoList));
        var titleProperty = entityType?.FindProperty("Title");

        // Assert
        Assert.That(titleProperty, Is.Not.Null, "Title property should be configured");
        Assert.That(titleProperty!.IsNullable, Is.False,
            "Title should be required (not nullable)");
    }

    [Test]
    public void TodoListConfiguration_ShouldConfigure_ColourAsOwnedEntity()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<TodoListDbContextForTest>()
            .UseInMemoryDatabase("ConfigTestDb_Colour_" + Guid.NewGuid())
            .Options;

        // Act
        using var context = new TodoListDbContextForTest(options);
        var entityType = context.Model.FindEntityType(typeof(TodoList));

        // Assert
        Assert.That(entityType, Is.Not.Null, "TodoList entity type should exist");
        var navigations = entityType!.GetNavigations();
        var colourNavigation = navigations.FirstOrDefault(n => n.Name == "Colour");
        // Colour is owned, so check owned entity types
        var ownedTypes = context.Model.GetEntityTypes()
            .Where(e => e.IsOwned())
            .ToList();
        Assert.That(ownedTypes, Is.Not.Empty, "There should be at least one owned entity type (Colour)");
    }
}

// Helper DbContext for testing configuration in isolation
public class TodoListDbContextForTest : DbContext
{
    public TodoListDbContextForTest(DbContextOptions<TodoListDbContextForTest> options) : base(options) { }

    public DbSet<TodoList> TodoLists => Set<TodoList>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        new TodoListConfiguration().Configure(builder.Entity<TodoList>());
    }
}
