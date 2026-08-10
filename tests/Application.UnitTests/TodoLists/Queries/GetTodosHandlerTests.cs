using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.TodoLists.Queries.GetTodos;
using Moq;
using NUnit.Framework;
using Shouldly;

namespace CleanArchitecture.Application.UnitTests.TodoLists.Queries;

public class GetTodosHandlerTests
{
    private Mock<ITodoListServiceClient> _todoListClient = null!;

    [SetUp]
    public void Setup()
    {
        _todoListClient = new Mock<ITodoListServiceClient>();
    }

    [Test]
    public async Task Handle_ShouldCallGetTodosAsyncOnClient_AndReturnResult()
    {
        // Arrange
        var expectedVm = new TodosVm
        {
            Lists = [new TodoListDto { Id = 1, Title = "Test List" }]
        };

        _todoListClient
            .Setup(c => c.GetTodosAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedVm);

        var handler = new GetTodosQueryHandler(_todoListClient.Object);
        var query = new GetTodosQuery();

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.ShouldBe(expectedVm);
        _todoListClient.Verify(
            c => c.GetTodosAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task Handle_ShouldNotReferenceApplicationDbContext()
    {
        // Arrange - handler should only need ITodoListServiceClient, not IApplicationDbContext or IMapper
        var expectedVm = new TodosVm();

        _todoListClient
            .Setup(c => c.GetTodosAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedVm);

        var handler = new GetTodosQueryHandler(_todoListClient.Object);
        var query = new GetTodosQuery();

        // Act
        var result = await handler.Handle(query, CancellationToken.None);

        // Assert - if handler used IApplicationDbContext/IMapper, it would fail since we didn't provide them
        result.ShouldBe(expectedVm);
    }
}
