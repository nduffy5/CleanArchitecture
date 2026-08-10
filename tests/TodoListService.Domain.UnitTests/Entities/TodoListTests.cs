using NUnit.Framework;
using Shouldly;
using TodoListService.Domain.Entities;
using TodoListService.Domain.ValueObjects;

namespace TodoListService.Domain.UnitTests.Entities;

[TestFixture]
public class TodoListTests
{
    [Test]
    public void TodoList_CanBeInstantiated()
    {
        var list = new TodoList();
        list.ShouldNotBeNull();
    }

    [Test]
    public void TodoList_HasTitleProperty()
    {
        var list = new TodoList { Title = "My List" };
        list.Title.ShouldBe("My List");
    }

    [Test]
    public void TodoList_HasColourProperty_DefaultsToGrey()
    {
        var list = new TodoList();
        list.Colour.ShouldBe(Colour.Grey);
    }

    [Test]
    public void TodoList_HasIdProperty()
    {
        var list = new TodoList { Id = 42 };
        list.Id.ShouldBe(42);
    }

    [Test]
    public void TodoList_HasAuditableProperties()
    {
        var now = DateTimeOffset.UtcNow;
        var list = new TodoList
        {
            Created = now,
            CreatedBy = "user1",
            LastModified = now,
            LastModifiedBy = "user2"
        };

        list.Created.ShouldBe(now);
        list.CreatedBy.ShouldBe("user1");
        list.LastModified.ShouldBe(now);
        list.LastModifiedBy.ShouldBe("user2");
    }

    [Test]
    public void TodoList_DoesNotHaveItemsNavigationProperty()
    {
        // The TodoList entity in TodoListService must NOT have a navigation property
        // to TodoItem entities — the relationship is severed at the domain boundary.
        var todoListType = typeof(TodoList);
        var itemsProperty = todoListType.GetProperty("Items");
        itemsProperty.ShouldBeNull("TodoList in TodoListService should not have an Items navigation property to TodoItem entities");
    }

    [Test]
    public void TodoList_HasTodoItemIdsCollection()
    {
        var list = new TodoList();
        list.TodoItemIds.ShouldNotBeNull();
        list.TodoItemIds.ShouldBeEmpty();
    }

    [Test]
    public void TodoList_SupportsDomainEvents()
    {
        var list = new TodoList();
        list.DomainEvents.ShouldNotBeNull();
        list.DomainEvents.ShouldBeEmpty();
    }
}
