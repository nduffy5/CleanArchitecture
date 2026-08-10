using NUnit.Framework;
using Shouldly;
using TodoListService.Domain.Common;

namespace TodoListService.Domain.UnitTests.Common;

// Concrete implementation for testing
internal class TestEntity : BaseEntity
{
}

internal class TestEvent : BaseEvent
{
}

[TestFixture]
public class BaseEntityTests
{
    [Test]
    public void BaseEntity_HasIdProperty()
    {
        var entity = new TestEntity { Id = 5 };
        entity.Id.ShouldBe(5);
    }

    [Test]
    public void BaseEntity_DomainEvents_StartsEmpty()
    {
        var entity = new TestEntity();
        entity.DomainEvents.ShouldBeEmpty();
    }

    [Test]
    public void BaseEntity_CanAddDomainEvent()
    {
        var entity = new TestEntity();
        var evt = new TestEvent();
        entity.AddDomainEvent(evt);
        entity.DomainEvents.ShouldContain(evt);
    }

    [Test]
    public void BaseEntity_CanRemoveDomainEvent()
    {
        var entity = new TestEntity();
        var evt = new TestEvent();
        entity.AddDomainEvent(evt);
        entity.RemoveDomainEvent(evt);
        entity.DomainEvents.ShouldBeEmpty();
    }

    [Test]
    public void BaseEntity_CanClearDomainEvents()
    {
        var entity = new TestEntity();
        entity.AddDomainEvent(new TestEvent());
        entity.AddDomainEvent(new TestEvent());
        entity.ClearDomainEvents();
        entity.DomainEvents.ShouldBeEmpty();
    }
}
