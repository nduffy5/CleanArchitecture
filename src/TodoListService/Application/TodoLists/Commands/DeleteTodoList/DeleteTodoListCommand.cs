using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoListService.Infrastructure.Data;

namespace TodoListService.Application.TodoLists.Commands.DeleteTodoList;

public record DeleteTodoListCommand(int Id) : IRequest;

public class DeleteTodoListCommandHandler : IRequestHandler<DeleteTodoListCommand>
{
    private readonly TodoListDbContext _context;

    public DeleteTodoListCommandHandler(TodoListDbContext context)
    {
        _context = context;
    }

    public async Task Handle(DeleteTodoListCommand request, CancellationToken cancellationToken)
    {
        var entity = await _context.TodoLists
            .Where(l => l.Id == request.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (entity is null)
            throw new KeyNotFoundException($"TodoList with id {request.Id} not found.");

        _context.TodoLists.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
