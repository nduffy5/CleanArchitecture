using System.Net;
using System.Net.Http.Json;

namespace CleanArchitecture.Application.FunctionalTests.TodoLists.Commands;

/// <summary>
/// Verifies that unauthenticated HTTP POST requests to mutation endpoints return HTTP 401.
/// This test uses the real HTTP pipeline (WebApplicationFactory) rather than MediatR directly,
/// so it exercises the full ASP.NET Core authentication/authorization middleware stack.
/// </summary>
public class UnauthenticatedMutationTests : TestBase
{
    [Test]
    public async Task Post_CreateTodoList_WithoutAuthentication_Returns401()
    {
        // Arrange – create an HTTP client with no authentication token
        // The mock IUser returns null for Id when _userId is null (no RunAs* called)
        var client = FunctionalTestSetup.Factory!.CreateClient();

        var payload = new { Title = "Unauthorized List" };

        // Act
        var response = await client.PostAsJsonAsync("/api/TodoLists", payload);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
