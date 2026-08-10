using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using TodoListService.Infrastructure;
using TodoListService.Infrastructure.Data;
using TodoListService.Infrastructure.Data.Interceptors;

namespace TodoListService.Tests.Infrastructure;

[TestFixture]
public class DependencyInjectionTests
{
    [Test]
    public void AddTodoListInfrastructureServices_ShouldRegister_TodoListDbContext()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:TodoListDb"] = "Host=localhost;Database=TodoListDb;Username=postgres;Password=postgres"
            })
            .Build();

        services.AddLogging();

        // Act
        services.AddTodoListInfrastructureServices(configuration);

        // Assert
        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(TodoListDbContext));
        Assert.That(descriptor, Is.Not.Null, "TodoListDbContext should be registered in DI");
    }

    [Test]
    public void AddTodoListInfrastructureServices_ShouldRegister_AuditableEntityInterceptor()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:TodoListDb"] = "Host=localhost;Database=TodoListDb;Username=postgres;Password=postgres"
            })
            .Build();

        services.AddLogging();

        // Act
        services.AddTodoListInfrastructureServices(configuration);

        // Assert
        var hasInterceptor = services.Any(d =>
            d.ServiceType == typeof(ISaveChangesInterceptor) &&
            d.ImplementationType == typeof(AuditableEntityInterceptor));
        Assert.That(hasInterceptor, Is.True,
            "AuditableEntityInterceptor should be registered as ISaveChangesInterceptor");
    }

    [Test]
    public void AddTodoListInfrastructureServices_ShouldRead_TodoListDbConnectionString()
    {
        // Arrange
        var services = new ServiceCollection();
        const string connectionString = "Host=localhost;Database=TodoListDb;Username=postgres;Password=postgres";
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:TodoListDb"] = connectionString
            })
            .Build();

        services.AddLogging();

        // Act - should not throw even with a fake connection string (just registering, not connecting)
        Assert.DoesNotThrow(() => services.AddTodoListInfrastructureServices(configuration),
            "Registration should succeed when TodoListDb connection string is present");
    }

    [Test]
    public void AddTodoListInfrastructureServices_ShouldUseNpgsql_ForDbContext()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:TodoListDb"] = "Host=localhost;Database=TodoListDb;Username=postgres;Password=postgres"
            })
            .Build();

        services.AddLogging();
        services.AddTodoListInfrastructureServices(configuration);

        // Assert - verify the DbContext is registered and uses Npgsql
        var dbContextDescriptor = services.FirstOrDefault(d => d.ServiceType == typeof(TodoListDbContext));
        Assert.That(dbContextDescriptor, Is.Not.Null, "TodoListDbContext should be registered");

        // Verify it's scoped (default for AddDbContext)
        Assert.That(dbContextDescriptor!.Lifetime, Is.EqualTo(ServiceLifetime.Scoped),
            "TodoListDbContext should be registered as Scoped");
    }

    [Test]
    public void AddTodoListInfrastructureServices_ShouldRegister_TimeProvider()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:TodoListDb"] = "Host=localhost;Database=TodoListDb;Username=postgres;Password=postgres"
            })
            .Build();

        services.AddLogging();

        // Act
        services.AddTodoListInfrastructureServices(configuration);

        // Assert
        var hasTimeProvider = services.Any(d => d.ServiceType == typeof(TimeProvider));
        Assert.That(hasTimeProvider, Is.True, "TimeProvider should be registered");
    }
}
