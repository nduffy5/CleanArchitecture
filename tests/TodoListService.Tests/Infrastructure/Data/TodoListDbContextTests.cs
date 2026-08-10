using System.Reflection;
using CleanArchitecture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using TodoListService.Infrastructure.Data;

namespace TodoListService.Tests.Infrastructure.Data;

[TestFixture]
public class TodoListDbContextTests
{
    [Test]
    public void TodoListDbContext_ShouldInheritDbContext_NotIdentityDbContext()
    {
        // Arrange & Act
        var baseType = typeof(TodoListDbContext).BaseType;

        // Assert
        Assert.That(baseType, Is.EqualTo(typeof(DbContext)),
            "TodoListDbContext should inherit directly from DbContext, not IdentityDbContext");
    }

    [Test]
    public void TodoListDbContext_ShouldHave_TodoListsDbSet()
    {
        // Arrange & Act
        var property = typeof(TodoListDbContext).GetProperty("TodoLists");

        // Assert
        Assert.That(property, Is.Not.Null, "TodoListDbContext should have a TodoLists property");
        Assert.That(property!.PropertyType, Is.EqualTo(typeof(DbSet<TodoList>)),
            "TodoLists property should be of type DbSet<TodoList>");
    }

    [Test]
    public void TodoListDbContext_ShouldNotHave_TodoItemsDbSet()
    {
        // Arrange & Act
        var property = typeof(TodoListDbContext).GetProperty("TodoItems");

        // Assert
        Assert.That(property, Is.Null, "TodoListDbContext should NOT have a TodoItems property (it's a separate service)");
    }

    [Test]
    public void TodoListDbContext_ShouldAccept_DbContextOptions()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<TodoListDbContext>()
            .UseInMemoryDatabase("TestDb")
            .Options;

        // Act & Assert
        Assert.DoesNotThrow(() =>
        {
            using var context = new TodoListDbContext(options);
        }, "TodoListDbContext should be constructable with DbContextOptions<TodoListDbContext>");
    }

    [Test]
    public void TodoListDbContext_ShouldApply_TodoListConfiguration()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<TodoListDbContext>()
            .UseInMemoryDatabase("TestConfigDb")
            .Options;

        // Act
        using var context = new TodoListDbContext(options);
        var entityType = context.Model.FindEntityType(typeof(TodoList));

        // Assert
        Assert.That(entityType, Is.Not.Null, "TodoList entity should be configured in the model");

        var titleProperty = entityType!.FindProperty("Title");
        Assert.That(titleProperty, Is.Not.Null, "Title property should exist on TodoList entity");
        Assert.That(titleProperty!.GetMaxLength(), Is.EqualTo(200),
            "Title should have MaxLength of 200 as configured");
    }
}
