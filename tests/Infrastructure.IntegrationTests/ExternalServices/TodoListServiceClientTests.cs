using System.Net;
using System.Text;
using System.Text.Json;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Infrastructure.ExternalServices;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Moq;
using Moq.Protected;

namespace CleanArchitecture.Infrastructure.IntegrationTests.ExternalServices;

[TestFixture]
public class TodoListServiceClientTests
{
    private const string BaseUrl = "http://todolist-service";
    private const string BearerToken = "test-bearer-token-abc123";

    private Mock<HttpMessageHandler> _mockHandler = null!;
    private Mock<IHttpContextAccessor> _mockHttpContextAccessor = null!;
    private IConfiguration _configuration = null!;
    private HttpClient _httpClient = null!;
    private TodoListServiceClient _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _mockHandler = new Mock<HttpMessageHandler>();

        _httpClient = new HttpClient(_mockHandler.Object)
        {
            BaseAddress = new Uri(BaseUrl)
        };

        var configData = new Dictionary<string, string?>
        {
            ["Services:TodoListService"] = BaseUrl
        };
        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData)
            .Build();

        // Set up IHttpContextAccessor with a bearer token
        var mockHttpContext = new Mock<HttpContext>();
        var mockRequest = new Mock<HttpRequest>();
        var mockHeaders = new Mock<IHeaderDictionary>();

        mockRequest.Setup(r => r.Headers).Returns(mockHeaders.Object);
        mockHeaders.Setup(h => h["Authorization"])
            .Returns(new Microsoft.Extensions.Primitives.StringValues($"Bearer {BearerToken}"));
        mockHttpContext.Setup(c => c.Request).Returns(mockRequest.Object);

        _mockHttpContextAccessor = new Mock<IHttpContextAccessor>();
        _mockHttpContextAccessor.Setup(a => a.HttpContext).Returns(mockHttpContext.Object);

        _sut = new TodoListServiceClient(_httpClient, _configuration, _mockHttpContextAccessor.Object);
    }

    [TearDown]
    public void TearDown()
    {
        _httpClient.Dispose();
    }

    [Test]
    public async Task CreateTodoListAsync_SendsPostToCorrectEndpoint()
    {
        // Arrange
        var request = new CreateTodoListRequest("My List", "#FF0000");
        var responseContent = JsonSerializer.Serialize(new { id = 42 });

        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.Is<HttpRequestMessage>(req =>
                    req.Method == HttpMethod.Post &&
                    req.RequestUri != null &&
                    req.RequestUri.ToString() == $"{BaseUrl}/todolists"),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.Created,
                Content = new StringContent(responseContent, Encoding.UTF8, "application/json")
            });

        // Act
        var result = await _sut.CreateTodoListAsync(request);

        // Assert
        Assert.That(result, Is.EqualTo(42));
    }

    [Test]
    public async Task CreateTodoListAsync_SendsCorrectJsonBody()
    {
        // Arrange
        var request = new CreateTodoListRequest("Shopping List", "#00FF00");
        HttpRequestMessage? capturedRequest = null;

        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((req, _) => capturedRequest = req)
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.Created,
                Content = new StringContent(JsonSerializer.Serialize(new { id = 1 }), Encoding.UTF8, "application/json")
            });

        // Act
        await _sut.CreateTodoListAsync(request);

        // Assert
        Assert.That(capturedRequest, Is.Not.Null);
        var bodyJson = await capturedRequest!.Content!.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(bodyJson);
        var root = doc.RootElement;

        Assert.That(root.GetProperty("title").GetString(), Is.EqualTo("Shopping List"));
        Assert.That(root.GetProperty("colour").GetString(), Is.EqualTo("#00FF00"));
    }

    [Test]
    public async Task CreateTodoListAsync_ForwardsBearerTokenInAuthorizationHeader()
    {
        // Arrange
        var request = new CreateTodoListRequest("My List", null);
        HttpRequestMessage? capturedRequest = null;

        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((req, _) => capturedRequest = req)
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.Created,
                Content = new StringContent(JsonSerializer.Serialize(new { id = 5 }), Encoding.UTF8, "application/json")
            });

        // Act
        await _sut.CreateTodoListAsync(request);

        // Assert
        Assert.That(capturedRequest, Is.Not.Null);
        Assert.That(capturedRequest!.Headers.Authorization, Is.Not.Null);
        Assert.That(capturedRequest.Headers.Authorization!.Scheme, Is.EqualTo("Bearer"));
        Assert.That(capturedRequest.Headers.Authorization.Parameter, Is.EqualTo(BearerToken));
    }

    [Test]
    public async Task CreateTodoListAsync_WhenNoHttpContext_DoesNotSetAuthorizationHeader()
    {
        // Arrange
        _mockHttpContextAccessor.Setup(a => a.HttpContext).Returns((HttpContext?)null);

        var request = new CreateTodoListRequest("My List", null);
        HttpRequestMessage? capturedRequest = null;

        _mockHandler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Callback<HttpRequestMessage, CancellationToken>((req, _) => capturedRequest = req)
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.Created,
                Content = new StringContent(JsonSerializer.Serialize(new { id = 7 }), Encoding.UTF8, "application/json")
            });

        // Act
        await _sut.CreateTodoListAsync(request);

        // Assert
        Assert.That(capturedRequest, Is.Not.Null);
        Assert.That(capturedRequest!.Headers.Authorization, Is.Null);
    }
}
