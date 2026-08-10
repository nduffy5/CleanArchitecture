using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.TodoLists.Commands.DeleteTodoList;
using Moq;
using NUnit.Framework;

namespace CleanArchitecture.Application.UnitTests.TodoLists.Commands;

public class DeleteTodoListHandlerTests
{
    private Mock<ITodoListServiceClient> _todoListClient = null!;

    [SetUp]
    public void Setup()
    {
        _todoListClient = new Mock<ITodoListServiceClient>();
    }

    [Test]
    public async Task Handle_ShouldCallDeleteTodoListAsyncOnClient()
    {
        // Arrange
        const int id = 3;

        _todoListClient
            .Setup(c => c.DeleteTodoListAsync(id, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var handler = new DeleteTodoListCommandHandler(_todoListClient.Object);
        var command = new DeleteTodoListCommand(id);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        _todoListClient.Verify(
            c => c.DeleteTodoListAsync(id, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task Handle_ShouldNotReferenceApplicationDbContext()
    {
        // Arrange - handler should only need ITodoListServiceClient, not IApplicationDbContext
        _todoListClient
            .Setup(c => c.DeleteTodoListAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var handler = new DeleteTodoListCommandHandler(_todoListClient.Object);
        var command = new DeleteTodoListCommand(99);

        // Act & Assert - if handler used IApplicationDbContext, it would fail since we didn't provide one
        await handler.Handle(command, CancellationToken.None);

        _todoListClient.Verify(
            c => c.DeleteTodoListAsync(99, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
