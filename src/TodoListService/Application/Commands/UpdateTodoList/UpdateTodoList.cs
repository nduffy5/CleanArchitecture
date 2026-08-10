using CleanArchitecture.Domain.ValueObjects;
using TodoListService.Application.Common.Exceptions;
using TodoListService.Application.Common.Interfaces;
using TodoListService.Application.Common.Security;
using TodoListService.Infrastructure.Data;

namespace TodoListService.Application.Commands.UpdateTodoList;

[Authorize]
public record UpdateTodoListCommand : IRequest
{
    public int Id { get; init; }

    public string? Title { get; init; }

    public string? Colour { get; init; }
}

public class UpdateTodoListCommandHandler : IRequestHandler<UpdateTodoListCommand>
{
    private readonly TodoListDbContext _context;
    private readonly IUser _user;

    public UpdateTodoListCommandHandler(TodoListDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    public async Task Handle(UpdateTodoListCommand request, CancellationToken cancellationToken)
    {
        var entity = await _context.TodoLists
            .FindAsync([request.Id], cancellationToken);

        Guard.Against.NotFound(request.Id, entity);

        if (entity.CreatedBy != _user.Id)
        {
            throw new ForbiddenAccessException();
        }

        entity.Title = request.Title;

        if (request.Colour is not null)
        {
            entity.Colour = Colour.From(request.Colour);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
