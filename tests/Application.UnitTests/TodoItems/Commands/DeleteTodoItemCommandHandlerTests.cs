using CleanArchitecture.Application.Common.Exceptions;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.TodoItems.Commands.DeleteTodoItem;
using CleanArchitecture.Application.UnitTests.Common.TestHelpers;
using CleanArchitecture.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;

namespace CleanArchitecture.Application.UnitTests.TodoItems.Commands;

[TestFixture]
public class DeleteTodoItemCommandHandlerTests
{
    private Mock<IApplicationDbContext> _context = null!;
    private Mock<IUser> _user = null!;

    [SetUp]
    public void SetUp()
    {
        _context = new Mock<IApplicationDbContext>();
        _user = new Mock<IUser>();
    }

    [Test]
    public async Task Handle_WhenCreatedByMatchesCurrentUser_ShouldRemoveItem()
    {
        // Arrange
        const string userId = "user-123";
        const int itemId = 1;

        _user.Setup(u => u.Id).Returns(userId);

        var todoItem = new TodoItem { Id = itemId, Title = "Test Item", CreatedBy = userId };

        var items = new List<TodoItem> { todoItem }.AsQueryable();
        var mockDbSet = CreateMockDbSet(items);

        _context.Setup(c => c.TodoItems).Returns(mockDbSet.Object);
        _context.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var handler = new DeleteTodoItemCommandHandler(_context.Object, _user.Object);

        // Act
        await handler.Handle(new DeleteTodoItemCommand(itemId), CancellationToken.None);

        // Assert
        mockDbSet.Verify(d => d.Remove(todoItem), Times.Once);
        _context.Verify(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public void Handle_WhenCreatedByDoesNotMatchCurrentUser_ShouldThrowForbiddenAccessException()
    {
        // Arrange
        const string currentUserId = "user-123";
        const string otherUserId = "user-456";
        const int itemId = 1;

        _user.Setup(u => u.Id).Returns(currentUserId);

        var todoItem = new TodoItem { Id = itemId, Title = "Test Item", CreatedBy = otherUserId };

        var items = new List<TodoItem> { todoItem }.AsQueryable();
        var mockDbSet = CreateMockDbSet(items);

        _context.Setup(c => c.TodoItems).Returns(mockDbSet.Object);

        var handler = new DeleteTodoItemCommandHandler(_context.Object, _user.Object);

        // Act & Assert
        Assert.ThrowsAsync<ForbiddenAccessException>(async () =>
            await handler.Handle(new DeleteTodoItemCommand(itemId), CancellationToken.None));
    }

    [Test]
    public void Handle_WhenItemDoesNotExist_ShouldThrowForbiddenAccessException()
    {
        // Arrange
        const string currentUserId = "user-123";
        const int itemId = 99;

        _user.Setup(u => u.Id).Returns(currentUserId);

        var items = new List<TodoItem>().AsQueryable();
        var mockDbSet = CreateMockDbSet(items);

        _context.Setup(c => c.TodoItems).Returns(mockDbSet.Object);

        var handler = new DeleteTodoItemCommandHandler(_context.Object, _user.Object);

        // Act & Assert
        Assert.ThrowsAsync<ForbiddenAccessException>(async () =>
            await handler.Handle(new DeleteTodoItemCommand(itemId), CancellationToken.None));
    }

    private static Mock<DbSet<TodoItem>> CreateMockDbSet(IQueryable<TodoItem> items)
    {
        var mockDbSet = new Mock<DbSet<TodoItem>>();
        mockDbSet.As<IAsyncEnumerable<TodoItem>>()
            .Setup(m => m.GetAsyncEnumerator(It.IsAny<CancellationToken>()))
            .Returns(new TestAsyncEnumerator<TodoItem>(items.GetEnumerator()));
        mockDbSet.As<IQueryable<TodoItem>>()
            .Setup(m => m.Provider)
            .Returns(new TestAsyncQueryProvider<TodoItem>(items.Provider));
        mockDbSet.As<IQueryable<TodoItem>>().Setup(m => m.Expression).Returns(items.Expression);
        mockDbSet.As<IQueryable<TodoItem>>().Setup(m => m.ElementType).Returns(items.ElementType);
        mockDbSet.As<IQueryable<TodoItem>>().Setup(m => m.GetEnumerator()).Returns(items.GetEnumerator());
        return mockDbSet;
    }
}
