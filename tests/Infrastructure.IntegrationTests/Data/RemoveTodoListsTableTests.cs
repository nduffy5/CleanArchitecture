using System.Reflection;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace CleanArchitecture.Infrastructure.IntegrationTests.Data;

/// <summary>
/// TDD tests verifying that TodoList has been removed from the monolith DbContext
/// and that TodoItem retains ListId but loses the navigation property.
/// </summary>
[TestFixture]
public class RemoveTodoListsTableTests
{
    [Test]
    public void IApplicationDbContext_ShouldNotHave_TodoListsProperty()
    {
        // Arrange
        var interfaceType = typeof(IApplicationDbContext);

        // Act
        var property = interfaceType.GetProperty("TodoLists");

        // Assert
        Assert.That(property, Is.Null,
            "IApplicationDbContext should not expose DbSet<TodoList> TodoLists");
    }

    [Test]
    public void ApplicationDbContext_ShouldNotHave_TodoListsProperty()
    {
        // Arrange
        var contextType = typeof(ApplicationDbContext);

        // Act
        var property = contextType.GetProperty("TodoLists");

        // Assert
        Assert.That(property, Is.Null,
            "ApplicationDbContext should not expose DbSet<TodoList> TodoLists");
    }

    [Test]
    public void TodoItem_ShouldRetain_ListIdProperty()
    {
        // Arrange
        var todoItemType = typeof(TodoItem);

        // Act
        var property = todoItemType.GetProperty("ListId");

        // Assert
        Assert.That(property, Is.Not.Null,
            "TodoItem should retain the ListId integer property");
        Assert.That(property!.PropertyType, Is.EqualTo(typeof(int)),
            "TodoItem.ListId should be of type int");
    }

    [Test]
    public void TodoItem_ShouldNotHave_ListNavigationProperty()
    {
        // Arrange
        var todoItemType = typeof(TodoItem);

        // Act
        var property = todoItemType.GetProperty("List");

        // Assert
        Assert.That(property, Is.Null,
            "TodoItem should not have a 'List' navigation property to TodoList");
    }

    [Test]
    public void ApplicationDbContext_ShouldHave_TodoItemsProperty()
    {
        // Arrange
        var contextType = typeof(ApplicationDbContext);

        // Act
        var property = contextType.GetProperty("TodoItems");

        // Assert
        Assert.That(property, Is.Not.Null,
            "ApplicationDbContext should still expose DbSet<TodoItem> TodoItems");
    }

    [Test]
    public void IApplicationDbContext_ShouldHave_TodoItemsProperty()
    {
        // Arrange
        var interfaceType = typeof(IApplicationDbContext);

        // Act
        var property = interfaceType.GetProperty("TodoItems");

        // Assert
        Assert.That(property, Is.Not.Null,
            "IApplicationDbContext should still expose DbSet<TodoItem> TodoItems");
    }

    [Test]
    public void TodoListConfiguration_ShouldNotExist_InMonolithInfrastructure()
    {
        // Arrange
        var infrastructureAssembly = typeof(ApplicationDbContext).Assembly;

        // Act
        var todoListConfigType = infrastructureAssembly.GetTypes()
            .FirstOrDefault(t => t.Name == "TodoListConfiguration");

        // Assert
        Assert.That(todoListConfigType, Is.Null,
            "TodoListConfiguration should not exist in the monolith Infrastructure assembly");
    }

    [Test]
    public void MigrationExists_RemoveTodoListsTable()
    {
        // Arrange
        var infrastructureAssembly = typeof(ApplicationDbContext).Assembly;

        // Act - look for a migration type whose name contains "RemoveTodoListsTable"
        var migrationTypes = infrastructureAssembly.GetTypes()
            .Where(t => t.Name.Contains("RemoveTodoListsTable"))
            .ToList();

        // Assert
        Assert.That(migrationTypes, Is.Not.Empty,
            "A migration named '*RemoveTodoListsTable*' should exist in the Infrastructure assembly");
    }

    [Test]
    public void ApplicationDbContext_Model_ShouldNotContain_TodoListEntityType()
    {
        // Arrange - use SQLite in-memory via connection string
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite("DataSource=:memory:")
            .Options;

        // Act & Assert
        using var context = new ApplicationDbContext(options);
        var model = context.Model;
        var entityTypeNames = model.GetEntityTypes().Select(e => e.ClrType.Name).ToList();

        Assert.That(entityTypeNames, Does.Not.Contain("TodoList"),
            "ApplicationDbContext model should not contain TodoList entity type");
    }

    [Test]
    public void ApplicationDbContext_Model_ShouldContain_TodoItemEntityType()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite("DataSource=:memory:")
            .Options;

        // Act & Assert
        using var context = new ApplicationDbContext(options);
        var model = context.Model;
        var entityTypeNames = model.GetEntityTypes().Select(e => e.ClrType.Name).ToList();

        Assert.That(entityTypeNames, Does.Contain("TodoItem"),
            "ApplicationDbContext model should still contain TodoItem entity type");
    }
}
