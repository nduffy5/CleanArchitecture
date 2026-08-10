using MediatR;
using TodoListService.Application.TodoLists.Commands.CreateTodoList;
using TodoListService.Application.TodoLists.Commands.DeleteTodoList;
using TodoListService.Application.TodoLists.Commands.UpdateTodoList;
using TodoListService.Application.TodoLists.Queries.GetTodoLists;

namespace TodoListService.Endpoints;

public static class TodoListsEndpoints
{
    public static void MapTodoListEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/todolists")
            .RequireAuthorization();

        group.MapGet("/", async (ISender sender) =>
        {
            var result = await sender.Send(new GetTodoListsQuery());
            return Results.Ok(result);
        });

        group.MapPost("/", async (ISender sender, CreateTodoListCommand command) =>
        {
            var id = await sender.Send(command);
            return Results.Created($"/todolists/{id}", id);
        });

        group.MapPut("/{id}", async (ISender sender, int id, UpdateTodoListCommand command) =>
        {
            if (id != command.Id) return Results.BadRequest();
            await sender.Send(command);
            return Results.NoContent();
        });

        group.MapDelete("/{id}", async (ISender sender, int id) =>
        {
            await sender.Send(new DeleteTodoListCommand(id));
            return Results.NoContent();
        });
    }
}
