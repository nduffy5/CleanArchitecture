using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TodoListService.Data;
using TodoListService.Models;

var builder = WebApplication.CreateBuilder(args);

// Configure JWT Bearer authentication
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? "TodoListService-Integration-Test-Secret-Key-32chars!";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "TodoListService";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "TodoListServiceApi";

var signingKey = new SymmetricSecurityKey(
    System.Text.Encoding.UTF8.GetBytes(jwtKey));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// Configure EF Core with in-memory database
builder.Services.AddDbContext<TodoListDbContext>(options =>
    options.UseInMemoryDatabase("TodoListDb"));

var app = builder.Build();

// Ensure database is created
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TodoListDbContext>();
    db.Database.EnsureCreated();
}

app.UseAuthentication();
app.UseAuthorization();

// GET /todolists - returns only lists owned by the authenticated user
app.MapGet("/todolists", async (ClaimsPrincipal user, TodoListDbContext db) =>
{
    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (userId is null) return Results.Unauthorized();

    var lists = await db.TodoLists
        .Where(l => l.OwnerId == userId)
        .Select(l => new TodoListResponse(l.Id, l.Title, l.OwnerId, l.Created))
        .ToListAsync();

    return Results.Ok(lists);
}).RequireAuthorization();

// POST /todolists - creates a new list for the authenticated user
app.MapPost("/todolists", async (ClaimsPrincipal user, CreateTodoListRequest request, TodoListDbContext db) =>
{
    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (userId is null) return Results.Unauthorized();

    if (string.IsNullOrWhiteSpace(request.Title))
        return Results.BadRequest("Title is required.");

    var list = new TodoListItem
    {
        Title = request.Title,
        OwnerId = userId,
        Created = DateTimeOffset.UtcNow
    };

    db.TodoLists.Add(list);
    await db.SaveChangesAsync();

    return Results.Created($"/todolists/{list.Id}", new TodoListResponse(list.Id, list.Title, list.OwnerId, list.Created));
}).RequireAuthorization();

// DELETE /todolists/{id} - deletes a list, only if owned by the authenticated user
app.MapDelete("/todolists/{id:int}", async (int id, ClaimsPrincipal user, TodoListDbContext db) =>
{
    var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
    if (userId is null) return Results.Unauthorized();

    var list = await db.TodoLists.FindAsync(id);
    if (list is null) return Results.NotFound();

    if (list.OwnerId != userId) return Results.Forbid();

    db.TodoLists.Remove(list);
    await db.SaveChangesAsync();

    return Results.NoContent();
}).RequireAuthorization();

app.Run();

// Make Program accessible for WebApplicationFactory
public partial class Program { }
