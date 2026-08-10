using Microsoft.EntityFrameworkCore;
using TodoListService.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

var connectionString = builder.Configuration.GetConnectionString("TodoListDb")
    ?? "Host=localhost;Port=5432;Database=TodoListDb;Username=postgres;Password=postgres;";

builder.Services.AddDbContext<TodoListDbContext>(options =>
    options.UseNpgsql(connectionString));

var app = builder.Build();

app.MapDefaultEndpoints();

app.Run();
