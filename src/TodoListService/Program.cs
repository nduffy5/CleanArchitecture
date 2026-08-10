using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using TodoListService.Endpoints;
using TodoListService.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults (OpenTelemetry, health checks, service discovery)
builder.AddServiceDefaults();

// Register MediatR with all handlers in this assembly
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));

// Register EF Core with PostgreSQL
var connectionString = builder.Configuration.GetConnectionString("TodoListDb")
    ?? throw new InvalidOperationException("Connection string 'TodoListDb' not found.");

builder.Services.AddDbContext<TodoListDbContext>(options =>
    options.UseNpgsql(connectionString));

// Configure JWT Bearer authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = builder.Configuration["Jwt:Authority"];
        options.Audience = builder.Configuration["Jwt:Audience"];
        options.RequireHttpsMetadata = false;

        // Allow tokens without an authority (for development / shared secret scenarios)
        if (string.IsNullOrEmpty(options.Authority))
        {
            options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
            {
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = false,
                SignatureValidator = (token, _) =>
                {
                    var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
                    return handler.ReadJwtToken(token);
                }
            };
        }
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Run database migrations unconditionally (no EnsureDeleted, no seed data)
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<TodoListDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.UseAuthentication();
app.UseAuthorization();

// Map health and alive endpoints (available in all environments)
app.MapDefaultEndpoints();

// Map TodoList endpoints
app.MapTodoListEndpoints();

app.Run();

// Make Program accessible for testing
public partial class Program { }
