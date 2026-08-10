using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoListService.Infrastructure.Data;

namespace TodoListService.Application.TodoLists.Commands.UpdateTodoList;

public record UpdateTodoListCommand : IRequest
{
    public int Id { get; init; }
    public string? Title { get; init; }
    public string? Colour { get; init; }
}

public class UpdateTodoListCommandHandler : IRequestHandler<UpdateTodoListCommand>
{
    private readonly TodoListDbContext _context;

    public UpdateTodoListCommandHandler(TodoListDbContext context)
    {
        _context = context;
    }

    public async Task Handle(UpdateTodoListCommand request, CancellationToken cancellationToken)
    {
        var entity = await _context.TodoLists
            .FindAsync([request.Id], cancellationToken);

        if (entity is null)
            throw new KeyNotFoundException($"TodoList with id {request.Id} not found.");

        entity.Title = request.Title;
        entity.Colour = request.Colour;
        entity.LastModified = DateTimeOffset.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
    }
}
