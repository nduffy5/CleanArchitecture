using System.Reflection;
using NUnit.Framework;
using Shouldly;
using TodoListService.Domain.Common;
using TodoListService.Domain.Entities;
using TodoListService.Domain.Enums;
using TodoListService.Domain.ValueObjects;

namespace TodoListService.Domain.UnitTests;

/// <summary>
/// Tests that directly verify the acceptance criteria for copying TodoList domain entity
/// and value objects to TodoListService.
/// </summary>
[TestFixture]
public class AcceptanceCriteriaTests
{
    // ─── Criterion 1: TodoList entity exists ───────────────────────────────────

    [Test]
    public void Criterion1_TodoListEntityExists()
    {
        // src/TodoListService/Domain/Entities/TodoList.cs must exist (verified by type resolution)
        var type = typeof(TodoList);
        type.ShouldNotBeNull();
        type.Namespace.ShouldBe("TodoListService.Domain.Entities");
    }

    [Test]
    public void Criterion1_TodoList_InheritsFromBaseAuditableEntity()
    {
        typeof(TodoList).BaseType.ShouldBe(typeof(BaseAuditableEntity));
    }

    [Test]
    public void Criterion1_TodoList_HasTitleProperty()
    {
        var prop = typeof(TodoList).GetProperty("Title");
        prop.ShouldNotBeNull();
        prop!.PropertyType.ShouldBe(typeof(string));
    }

    [Test]
    public void Criterion1_TodoList_HasColourProperty()
    {
        var prop = typeof(TodoList).GetProperty("Colour");
        prop.ShouldNotBeNull();
        prop!.PropertyType.ShouldBe(typeof(Colour));
    }

    [Test]
    public void Criterion1_TodoList_ColourDefaultsToGrey()
    {
        var list = new TodoList();
        list.Colour.ShouldBe(Colour.Grey);
    }

    // ─── Criterion 2: Common base classes exist ────────────────────────────────

    [Test]
    public void Criterion2_BaseEntityExists()
    {
        var type = typeof(BaseEntity);
        type.ShouldNotBeNull();
        type.Namespace.ShouldBe("TodoListService.Domain.Common");
        type.IsAbstract.ShouldBeTrue();
    }

    [Test]
    public void Criterion2_BaseEntity_HasIdProperty()
    {
        var prop = typeof(BaseEntity).GetProperty("Id");
        prop.ShouldNotBeNull();
        prop!.PropertyType.ShouldBe(typeof(int));
    }

    [Test]
    public void Criterion2_BaseEntity_HasDomainEventsProperty()
    {
        var prop = typeof(BaseEntity).GetProperty("DomainEvents");
        prop.ShouldNotBeNull();
    }

    [Test]
    public void Criterion2_BaseAuditableEntityExists()
    {
        var type = typeof(BaseAuditableEntity);
        type.ShouldNotBeNull();
        type.Namespace.ShouldBe("TodoListService.Domain.Common");
        type.IsAbstract.ShouldBeTrue();
    }

    [Test]
    public void Criterion2_BaseAuditableEntity_InheritsFromBaseEntity()
    {
        typeof(BaseAuditableEntity).BaseType.ShouldBe(typeof(BaseEntity));
    }

    [Test]
    public void Criterion2_BaseAuditableEntity_HasAuditProperties()
    {
        var type = typeof(BaseAuditableEntity);
        type.GetProperty("Created").ShouldNotBeNull();
        type.GetProperty("CreatedBy").ShouldNotBeNull();
        type.GetProperty("LastModified").ShouldNotBeNull();
        type.GetProperty("LastModifiedBy").ShouldNotBeNull();
    }

    [Test]
    public void Criterion2_BaseEventExists()
    {
        var type = typeof(BaseEvent);
        type.ShouldNotBeNull();
        type.Namespace.ShouldBe("TodoListService.Domain.Common");
        type.IsAbstract.ShouldBeTrue();
    }

    [Test]
    public void Criterion2_BaseEvent_ImplementsINotification()
    {
        // BaseEvent must implement MediatR.INotification
        var iNotification = typeof(MediatR.INotification);
        iNotification.IsAssignableFrom(typeof(BaseEvent)).ShouldBeTrue();
    }

    // ─── Criterion 3: Colour value object exists ───────────────────────────────

    [Test]
    public void Criterion3_ColourValueObjectExists()
    {
        var type = typeof(Colour);
        type.ShouldNotBeNull();
        type.Namespace.ShouldBe("TodoListService.Domain.ValueObjects");
    }

    [Test]
    public void Criterion3_Colour_HasSupportedColours()
    {
        Colour.Red.ShouldNotBeNull();
        Colour.Orange.ShouldNotBeNull();
        Colour.Green.ShouldNotBeNull();
        Colour.Teal.ShouldNotBeNull();
        Colour.Blue.ShouldNotBeNull();
        Colour.Purple.ShouldNotBeNull();
        Colour.Grey.ShouldNotBeNull();
    }

    [Test]
    public void Criterion3_Colour_From_ReturnsCorrectColour()
    {
        var colour = Colour.From("#E05C4D");
        colour.Code.ShouldBe("#E05C4D");
    }

    [Test]
    public void Criterion3_Colour_From_ThrowsForUnsupportedCode()
    {
        Should.Throw<Exception>(() => Colour.From("##INVALID"));
    }

    [Test]
    public void Criterion3_Colour_ImplicitConversionToString()
    {
        string code = Colour.Red;
        code.ShouldBe("#E05C4D");
    }

    [Test]
    public void Criterion3_Colour_ExplicitConversionFromString()
    {
        var colour = (Colour)"#E05C4D";
        colour.ShouldBe(Colour.Red);
    }

    // ─── Criterion 4: PriorityLevel enum exists ────────────────────────────────

    [Test]
    public void Criterion4_PriorityLevelEnumExists()
    {
        var type = typeof(PriorityLevel);
        type.ShouldNotBeNull();
        type.Namespace.ShouldBe("TodoListService.Domain.Enums");
        type.IsEnum.ShouldBeTrue();
    }

    [Test]
    public void Criterion4_PriorityLevel_HasExpectedValues()
    {
        ((int)PriorityLevel.None).ShouldBe(0);
        ((int)PriorityLevel.Low).ShouldBe(1);
        ((int)PriorityLevel.Medium).ShouldBe(2);
        ((int)PriorityLevel.High).ShouldBe(3);
    }

    [Test]
    public void Criterion4_PriorityLevel_MatchesMonolithValues()
    {
        // Verify the enum values match the monolith's PriorityLevel
        var names = Enum.GetNames(typeof(PriorityLevel));
        names.ShouldContain("None");
        names.ShouldContain("Low");
        names.ShouldContain("Medium");
        names.ShouldContain("High");
        names.Length.ShouldBe(4);
    }

    // ─── Criterion 5: dotnet build succeeds ────────────────────────────────────
    // (Verified by the fact that this test assembly compiled and is running)

    [Test]
    public void Criterion5_AssemblyBuildsSuccessfully()
    {
        // If this test runs, the assembly compiled successfully
        var assembly = typeof(TodoList).Assembly;
        assembly.ShouldNotBeNull();
        assembly.GetName().Name.ShouldBe("TodoListService.Domain");
    }

    // ─── Criterion 6: TodoList does NOT have Items navigation property ─────────

    [Test]
    public void Criterion6_TodoList_DoesNotHaveItemsNavigationProperty()
    {
        var type = typeof(TodoList);
        var itemsProperty = type.GetProperty("Items");
        itemsProperty.ShouldBeNull(
            "TodoList in TodoListService must NOT have an 'Items' navigation property to TodoItem entities — " +
            "the relationship is severed at the domain boundary");
    }

    [Test]
    public void Criterion6_TodoList_DoesNotReferenceAnyTodoItemType()
    {
        // Ensure no property on TodoList references a TodoItem type
        var type = typeof(TodoList);
        var allProperties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance);
        foreach (var prop in allProperties)
        {
            var propTypeName = prop.PropertyType.Name;
            propTypeName.Contains("TodoItem").ShouldBeFalse(
                $"Property '{prop.Name}' of type '{propTypeName}' references TodoItem, which violates domain boundary");

            // Also check generic arguments (e.g., IList<TodoItem>)
            if (prop.PropertyType.IsGenericType)
            {
                foreach (var genericArg in prop.PropertyType.GetGenericArguments())
                {
                    genericArg.Name.Contains("TodoItem").ShouldBeFalse(
                        $"Property '{prop.Name}' has generic argument '{genericArg.Name}' referencing TodoItem");
                }
            }
        }
    }

    [Test]
    public void Criterion6_TodoList_HasTodoItemIdsCollection()
    {
        // Instead of Items, TodoList exposes IReadOnlyCollection<int> TodoItemIds
        var prop = typeof(TodoList).GetProperty("TodoItemIds");
        prop.ShouldNotBeNull("TodoList should expose TodoItemIds to reference items by ID");

        // Verify it's IReadOnlyCollection<int>
        var propType = prop!.PropertyType;
        propType.IsGenericType.ShouldBeTrue();

        var genericTypeDef = propType.GetGenericTypeDefinition();
        genericTypeDef.ShouldBe(typeof(IReadOnlyCollection<>));

        var genericArg = propType.GetGenericArguments()[0];
        genericArg.ShouldBe(typeof(int));
    }

    [Test]
    public void Criterion6_TodoList_TodoItemIds_IsEmptyByDefault()
    {
        var list = new TodoList();
        list.TodoItemIds.ShouldNotBeNull();
        list.TodoItemIds.Count.ShouldBe(0);
    }

    [Test]
    public void Criterion6_TodoList_TodoItemIds_IsReadOnly()
    {
        // The collection should be read-only (not directly mutable from outside)
        var prop = typeof(TodoList).GetProperty("TodoItemIds");
        prop.ShouldNotBeNull();

        // The property type should be IReadOnlyCollection<int>, not IList<int> or List<int>
        var propType = prop!.PropertyType;
        propType.ShouldBe(typeof(IReadOnlyCollection<int>));
    }

    // ─── Additional structural checks ──────────────────────────────────────────

    [Test]
    public void Structure_TodoList_InheritsAuditableProperties()
    {
        var list = new TodoList
        {
            Id = 1,
            Title = "Test List",
            Created = DateTimeOffset.UtcNow,
            CreatedBy = "tester",
            LastModified = DateTimeOffset.UtcNow,
            LastModifiedBy = "tester"
        };

        list.Id.ShouldBe(1);
        list.Title.ShouldBe("Test List");
        list.CreatedBy.ShouldBe("tester");
        list.LastModifiedBy.ShouldBe("tester");
    }

    [Test]
    public void Structure_TodoList_SupportsDomainEvents()
    {
        var list = new TodoList();
        list.DomainEvents.ShouldNotBeNull();
        list.DomainEvents.ShouldBeEmpty();
    }

    [Test]
    public void Structure_Namespaces_AreCorrect()
    {
        typeof(TodoList).Namespace.ShouldBe("TodoListService.Domain.Entities");
        typeof(BaseEntity).Namespace.ShouldBe("TodoListService.Domain.Common");
        typeof(BaseAuditableEntity).Namespace.ShouldBe("TodoListService.Domain.Common");
        typeof(BaseEvent).Namespace.ShouldBe("TodoListService.Domain.Common");
        typeof(Colour).Namespace.ShouldBe("TodoListService.Domain.ValueObjects");
        typeof(PriorityLevel).Namespace.ShouldBe("TodoListService.Domain.Enums");
    }
}
