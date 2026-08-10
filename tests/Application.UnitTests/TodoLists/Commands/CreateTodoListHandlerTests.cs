using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.TodoLists.Commands.CreateTodoList;
using Moq;
using NUnit.Framework;
using Shouldly;

namespace CleanArchitecture.Application.UnitTests.TodoLists.Commands;

public class CreateTodoListHandlerTests
{
    private Mock<ITodoListServiceClient> _todoListClient = null!;

    [SetUp]
    public void Setup()
    {
        _todoListClient = new Mock<ITodoListServiceClient>();
    }

    [Test]
    public async Task Handle_ShouldCallCreateTodoListAsyncOnClient_AndReturnResult()
    {
        // Arrange
        const string title = "My New List";
        const int expectedId = 42;

        _todoListClient
            .Setup(c => c.CreateTodoListAsync(title, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedId);

        var handler = new CreateTodoListCommandHandler(_todoListClient.Object);
        var command = new CreateTodoListCommand { Title = title };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(expectedId);
        _todoListClient.Verify(
            c => c.CreateTodoListAsync(title, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task Handle_ShouldNotReferenceApplicationDbContext()
    {
        // Arrange - handler should only need ITodoListServiceClient, not IApplicationDbContext
        const int expectedId = 7;
        _todoListClient
            .Setup(c => c.CreateTodoListAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedId);

        var handler = new CreateTodoListCommandHandler(_todoListClient.Object);
        var command = new CreateTodoListCommand { Title = "Test" };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert - if handler used IApplicationDbContext, it would fail since we didn't provide one
        result.ShouldBe(expectedId);
    }
}
