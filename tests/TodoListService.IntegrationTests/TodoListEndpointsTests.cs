using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using NUnit.Framework;
using Shouldly;

namespace TodoListService.IntegrationTests;

/// <summary>
/// Integration tests for the TodoListService HTTP endpoints.
/// Uses <see cref="TodoListServiceWebApplicationFactory"/> to spin up an in-process
/// test server backed by an in-memory database.
/// </summary>
[TestFixture]
public class TodoListEndpointsTests
{
    private TodoListServiceWebApplicationFactory _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new TodoListServiceWebApplicationFactory();
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    // -------------------------------------------------------------------------
    // Test 1: Unauthenticated POST /todolists returns 401
    // -------------------------------------------------------------------------

    [Test]
    public async Task Post_TodoLists_WithoutAuthentication_Returns401()
    {
        // Arrange – no Authorization header
        var request = new { Title = "My List" };

        // Act
        var response = await _client.PostAsJsonAsync("/todolists", request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // -------------------------------------------------------------------------
    // Test 2: Authenticated POST /todolists with valid body returns 201 + list ID
    // -------------------------------------------------------------------------

    [Test]
    public async Task Post_TodoLists_WithValidAuthentication_Returns201AndListId()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var token = JwtTokenHelper.GenerateToken(userId, "user@test.com");
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var request = new { Title = "My Integration Test List" };

        // Act
        var response = await _client.PostAsJsonAsync("/todolists", request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.TryGetProperty("id", out var idProp).ShouldBeTrue("Response body should contain an 'id' property");
        idProp.GetInt32().ShouldBeGreaterThan(0);
    }

    // -------------------------------------------------------------------------
    // Test 3: Authenticated DELETE /todolists/{id} for a list owned by a
    //         different user returns 403
    // -------------------------------------------------------------------------

    [Test]
    public async Task Delete_TodoList_OwnedByDifferentUser_Returns403()
    {
        // Arrange – User A creates a list
        var userAId = Guid.NewGuid().ToString();
        var tokenA = JwtTokenHelper.GenerateToken(userAId, "userA@test.com");

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokenA);

        var createResponse = await _client.PostAsJsonAsync("/todolists", new { Title = "User A's List" });
        createResponse.StatusCode.ShouldBe(HttpStatusCode.Created);

        var created = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var listId = created.GetProperty("id").GetInt32();

        // Act – User B attempts to delete User A's list
        var userBId = Guid.NewGuid().ToString();
        var tokenB = JwtTokenHelper.GenerateToken(userBId, "userB@test.com");

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokenB);

        var deleteResponse = await _client.DeleteAsync($"/todolists/{listId}");

        // Assert
        deleteResponse.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    // -------------------------------------------------------------------------
    // Test 4: Authenticated GET /todolists returns only lists owned by the
    //         authenticated user
    // -------------------------------------------------------------------------

    [Test]
    public async Task Get_TodoLists_ReturnsOnlyListsOwnedByAuthenticatedUser()
    {
        // Arrange – User A creates two lists
        var userAId = Guid.NewGuid().ToString();
        var tokenA = JwtTokenHelper.GenerateToken(userAId, "userA@test.com");
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokenA);

        await _client.PostAsJsonAsync("/todolists", new { Title = "User A – List 1" });
        await _client.PostAsJsonAsync("/todolists", new { Title = "User A – List 2" });

        // User B creates one list
        var userBId = Guid.NewGuid().ToString();
        var tokenB = JwtTokenHelper.GenerateToken(userBId, "userB@test.com");
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokenB);

        await _client.PostAsJsonAsync("/todolists", new { Title = "User B – List 1" });

        // Act – User A fetches their lists
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokenA);

        var response = await _client.GetAsync("/todolists");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var lists = await response.Content.ReadFromJsonAsync<JsonElement[]>();
        lists.ShouldNotBeNull();
        lists!.Length.ShouldBe(2, "User A should see exactly 2 lists");

        foreach (var list in lists)
        {
            list.GetProperty("ownerId").GetString().ShouldBe(userAId);
        }
    }
}
