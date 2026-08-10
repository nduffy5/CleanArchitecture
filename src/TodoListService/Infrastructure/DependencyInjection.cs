using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TodoListService.Infrastructure.Data;
using TodoListService.Infrastructure.Data.Interceptors;

namespace TodoListService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddTodoListInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("TodoListDb");

        Guard.Against.Null(connectionString, message: "Connection string 'TodoListDb' not found.");

        services.AddScoped<ISaveChangesInterceptor, AuditableEntityInterceptor>();

        services.AddDbContext<TodoListDbContext>((sp, options) =>
        {
            options.AddInterceptors(sp.GetServices<ISaveChangesInterceptor>());
            options.UseNpgsql(connectionString);
        });

        services.AddSingleton(TimeProvider.System);

        return services;
    }
}
