using CleanArchitecture.Infrastructure.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Shouldly;

namespace CleanArchitecture.ServiceDefaults.UnitTests.Extensions;

/// <summary>
/// Tests that AddDefaultHealthChecks registers the expected health checks,
/// including the DbContext check tagged "ready".
/// </summary>
[TestFixture]
public class AddDefaultHealthChecksTests
{
    private static ICollection<HealthCheckRegistration> GetRegistrations(WebApplication app)
    {
        return app.Services
            .GetRequiredService<IOptions<HealthCheckServiceOptions>>()
            .Value
            .Registrations;
    }

    [Test]
    public void AddDefaultHealthChecks_RegistersDbContextCheck_TaggedReady()
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();

        // Register ApplicationDbContext with SQLite (registration only, no connection needed)
        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlite("Data Source=:memory:"));

        // Act – call the extension under test
        builder.AddDefaultHealthChecks();

        var app = builder.Build();

        // Assert – the health check registry should contain a registration tagged "ready"
        var registrations = GetRegistrations(app);

        var readyCheck = registrations.FirstOrDefault(r => r.Tags.Contains("ready"));
        readyCheck.ShouldNotBeNull("Expected a health check tagged 'ready' (DbContext check) to be registered.");
    }

    [Test]
    public void AddDefaultHealthChecks_RegistersSelfCheck_TaggedLive()
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();

        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlite("Data Source=:memory:"));

        // Act
        builder.AddDefaultHealthChecks();

        var app = builder.Build();

        // Assert
        var registrations = GetRegistrations(app);

        var liveCheck = registrations.FirstOrDefault(r => r.Tags.Contains("live"));
        liveCheck.ShouldNotBeNull("Expected a health check tagged 'live' (self check) to be registered.");
    }
}
