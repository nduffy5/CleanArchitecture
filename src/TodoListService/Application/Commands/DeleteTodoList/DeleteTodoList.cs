using TodoListService.Application.Common.Exceptions;
using TodoListService.Application.Common.Interfaces;
using TodoListService.Application.Common.Security;
using TodoListService.Infrastructure.Data;

namespace TodoListService.Application.Commands.DeleteTodoList;

[Authorize]
public record DeleteTodoListCommand(int Id) : IRequest;

public class DeleteTodoListCommandHandler : IRequestHandler<DeleteTodoListCommand>
{
    private readonly TodoListDbContext _context;
    private readonly IUser _user;

    public DeleteTodoListCommandHandler(TodoListDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    public async Task Handle(DeleteTodoListCommand request, CancellationToken cancellationToken)
    {
        var entity = await _context.TodoLists
            .Where(l => l.Id == request.Id)
            .SingleOrDefaultAsync(cancellationToken);

        Guard.Against.NotFound(request.Id, entity);

        if (entity.CreatedBy != _user.Id)
        {
            throw new ForbiddenAccessException();
        }

        _context.TodoLists.Remove(entity);

        await _context.SaveChangesAsync(cancellationToken);
    }
}
