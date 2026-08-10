using CleanArchitecture.Application.Common.Behaviours;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.TodoItems.Commands.CreateTodoItem;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace CleanArchitecture.Application.UnitTests.Common.Behaviours;

public class RequestLoggerTests
{
    private Mock<ILogger<CreateTodoItemCommand>> _logger = null!;
    private Mock<IUser> _user = null!;
    private Mock<IIdentityService> _identityService = null!;

    [SetUp]
    public void Setup()
    {
        _logger = new Mock<ILogger<CreateTodoItemCommand>>();
        _user = new Mock<IUser>();
        _identityService = new Mock<IIdentityService>();
    }

    [Test]
    public async Task ShouldCallGetUserNameAsyncOnceIfAuthenticated()
    {
        _user.Setup(x => x.Id).Returns(Guid.NewGuid().ToString());

        var requestLogger = new LoggingBehaviour<CreateTodoItemCommand>(_logger.Object, _user.Object, _identityService.Object);

        await requestLogger.Process(new CreateTodoItemCommand { ListId = 1, Title = "title" }, new CancellationToken());

        _identityService.Verify(i => i.GetUserNameAsync(It.IsAny<string>()), Times.Once);
    }

    [Test]
    public async Task ShouldNotCallGetUserNameAsyncOnceIfUnauthenticated()
    {
        var requestLogger = new LoggingBehaviour<CreateTodoItemCommand>(_logger.Object, _user.Object, _identityService.Object);

        await requestLogger.Process(new CreateTodoItemCommand { ListId = 1, Title = "title" }, new CancellationToken());

        _identityService.Verify(i => i.GetUserNameAsync(It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task ShouldNotPassRequestObjectAsStructuredLoggingParameter()
    {
        // Arrange
        _user.Setup(x => x.Id).Returns(Guid.NewGuid().ToString());
        _identityService.Setup(x => x.GetUserNameAsync(It.IsAny<string>())).ReturnsAsync("testuser");

        var requestLogger = new LoggingBehaviour<CreateTodoItemCommand>(_logger.Object, _user.Object, _identityService.Object);
        var command = new CreateTodoItemCommand { ListId = 1, Title = "SensitiveTitle" };

        // Act
        await requestLogger.Process(command, new CancellationToken());

        // Assert: verify that the logger was called but the request object itself was NOT passed as an argument
        _logger.Verify(
            x => x.Log(
                It.IsAny<LogLevel>(),
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => DoesNotContainRequestObject(state, command)),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    [Test]
    public async Task ShouldLogRequestNameAndTraceId()
    {
        // Arrange
        _user.Setup(x => x.Id).Returns(Guid.NewGuid().ToString());
        _identityService.Setup(x => x.GetUserNameAsync(It.IsAny<string>())).ReturnsAsync("testuser");

        var requestLogger = new LoggingBehaviour<CreateTodoItemCommand>(_logger.Object, _user.Object, _identityService.Object);
        var command = new CreateTodoItemCommand { ListId = 1, Title = "title" };

        // Act
        await requestLogger.Process(command, new CancellationToken());

        // Assert: the log message template contains {RequestName} and {TraceId}
        _logger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => ContainsKey(state, "RequestName") && ContainsKey(state, "TraceId")),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    private static bool DoesNotContainRequestObject(object state, object request)
    {
        // The structured log state is an IReadOnlyList<KeyValuePair<string,object>>.
        // We check that none of the values IS the request object itself.
        if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
        {
            foreach (var pair in pairs)
            {
                if (ReferenceEquals(pair.Value, request))
                    return false;
            }
        }
        return true;
    }

    private static bool ContainsKey(object state, string key)
    {
        if (state is IEnumerable<KeyValuePair<string, object?>> pairs)
        {
            foreach (var pair in pairs)
            {
                if (pair.Key == key)
                    return true;
            }
        }
        return false;
    }
}
