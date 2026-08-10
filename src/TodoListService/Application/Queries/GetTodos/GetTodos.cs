using TodoListService.Application.Common.Interfaces;
using TodoListService.Application.Common.Security;
using TodoListService.Infrastructure.Data;

namespace TodoListService.Application.Queries.GetTodos;

[Authorize]
public record GetTodosQuery : IRequest<TodosVm>;

public class GetTodosQueryHandler : IRequestHandler<GetTodosQuery, TodosVm>
{
    private readonly TodoListDbContext _context;
    private readonly IUser _user;

    public GetTodosQueryHandler(TodoListDbContext context, IUser user)
    {
        _context = context;
        _user = user;
    }

    public async Task<TodosVm> Handle(GetTodosQuery request, CancellationToken cancellationToken)
    {
        var lists = await _context.TodoLists
            .AsNoTracking()
            .Where(l => l.CreatedBy == _user.Id)
            .OrderBy(l => l.Title)
            .Select(l => new TodoListDto
            {
                Id = l.Id,
                Title = l.Title,
                Colour = l.Colour.Code,
                ItemIds = l.Items.Select(i => i.Id).ToList()
            })
            .ToListAsync(cancellationToken);

        return new TodosVm
        {
            Lists = lists
        };
    }
}
