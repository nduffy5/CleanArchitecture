using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.TodoLists.Commands.UpdateTodoList;
using Moq;
using NUnit.Framework;

namespace CleanArchitecture.Application.UnitTests.TodoLists.Commands;

public class UpdateTodoListHandlerTests
{
    private Mock<ITodoListServiceClient> _todoListClient = null!;

    [SetUp]
    public void Setup()
    {
        _todoListClient = new Mock<ITodoListServiceClient>();
    }

    [Test]
    public async Task Handle_ShouldCallUpdateTodoListAsyncOnClient()
    {
        // Arrange
        const int id = 5;
        const string title = "Updated Title";

        _todoListClient
            .Setup(c => c.UpdateTodoListAsync(id, title, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var handler = new UpdateTodoListCommandHandler(_todoListClient.Object);
        var command = new UpdateTodoListCommand { Id = id, Title = title };

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        _todoListClient.Verify(
            c => c.UpdateTodoListAsync(id, title, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task Handle_ShouldNotReferenceApplicationDbContext()
    {
        // Arrange - handler should only need ITodoListServiceClient, not IApplicationDbContext
        _todoListClient
            .Setup(c => c.UpdateTodoListAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var handler = new UpdateTodoListCommandHandler(_todoListClient.Object);
        var command = new UpdateTodoListCommand { Id = 1, Title = "Test" };

        // Act & Assert - if handler used IApplicationDbContext, it would fail since we didn't provide one
        await handler.Handle(command, CancellationToken.None);

        _todoListClient.Verify(
            c => c.UpdateTodoListAsync(1, "Test", It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
