using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using NUnit.Framework;
using Shouldly;

namespace CleanArchitecture.ServiceDefaults.UnitTests.Extensions;

/// <summary>
/// Tests that /health and /alive endpoints are available unconditionally
/// (i.e. not gated behind IsDevelopment()).
/// </summary>
[TestFixture]
public class MapDefaultEndpointsTests
{
    private static WebApplication BuildApp(string environment)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Environment.EnvironmentName = environment;
        builder.WebHost.UseTestServer();

        // Register health checks (same as AddDefaultHealthChecks does)
        builder.Services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);

        builder.Services.AddRouting();

        var app = builder.Build();
        app.UseRouting();

        // This is the method under test
        app.MapDefaultEndpoints();

        return app;
    }

    [Test]
    public async Task HealthEndpoint_ReturnsOk_InDevelopment()
    {
        var app = BuildApp(Environments.Development);
        await app.StartAsync();

        var client = app.GetTestClient();
        var response = await client.GetAsync("/health");

        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);

        await app.StopAsync();
    }

    [Test]
    public async Task AliveEndpoint_ReturnsOk_InDevelopment()
    {
        var app = BuildApp(Environments.Development);
        await app.StartAsync();

        var client = app.GetTestClient();
        var response = await client.GetAsync("/alive");

        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);

        await app.StopAsync();
    }

    [Test]
    public async Task HealthEndpoint_ReturnsOk_InProduction()
    {
        var app = BuildApp(Environments.Production);
        await app.StartAsync();

        var client = app.GetTestClient();
        var response = await client.GetAsync("/health");

        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);

        await app.StopAsync();
    }

    [Test]
    public async Task AliveEndpoint_ReturnsOk_InProduction()
    {
        var app = BuildApp(Environments.Production);
        await app.StartAsync();

        var client = app.GetTestClient();
        var response = await client.GetAsync("/alive");

        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);

        await app.StopAsync();
    }

    [Test]
    public async Task HealthEndpoint_ReturnsOk_InStaging()
    {
        var app = BuildApp(Environments.Staging);
        await app.StartAsync();

        var client = app.GetTestClient();
        var response = await client.GetAsync("/health");

        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);

        await app.StopAsync();
    }

    [Test]
    public async Task AliveEndpoint_ReturnsOk_InStaging()
    {
        var app = BuildApp(Environments.Staging);
        await app.StartAsync();

        var client = app.GetTestClient();
        var response = await client.GetAsync("/alive");

        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);

        await app.StopAsync();
    }
}
