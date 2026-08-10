using CleanArchitecture.Shared;

var builder = DistributedApplication.CreateBuilder(args);

var monolithDb = builder
    .AddPostgres(Services.DatabaseServer)
    .WithLifetime(ContainerLifetime.Persistent)
    .AddDatabase(Services.Database);

var todoListDb = builder
    .AddPostgres("todolist-db")
    .WithLifetime(ContainerLifetime.Persistent)
    .AddDatabase("todolist-db");

var todoListService = builder
    .AddProject<Projects.TodoListService>("todolist-service")
    .WithReference(todoListDb)
    .WaitFor(todoListDb);

var web = builder.AddProject<Projects.Web>(Services.WebApi)
    .WithReference(monolithDb)
    .WaitFor(monolithDb)
    .WithReference(todoListService)
    .WaitFor(todoListService)
    .WithExternalHttpEndpoints()
    .WithAspNetCoreEnvironment()
    .WithUrlForEndpoint("http", url =>
    {
        url.DisplayText = "Scalar API Reference";
        url.Url = "/scalar";
    });

#if (!UseApiOnly)
if (builder.ExecutionContext.IsRunMode)
{
    builder.AddJavaScriptApp(Services.WebFrontend, "./../Web/ClientApp")
        .WithRunScript("start")
        .WithReference(web)
        .WaitFor(web)
        .WithHttpEndpoint(env: "PORT")
        .WithExternalHttpEndpoints();
}
#endif

builder.Build().Run();
