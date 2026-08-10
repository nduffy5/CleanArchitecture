using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoListService.Domain.Entities;
using TodoListService.Infrastructure.Data;

namespace TodoListService.Application.TodoLists.Queries.GetTodoLists;

public record GetTodoListsQuery : IRequest<List<TodoList>>;

public class GetTodoListsQueryHandler : IRequestHandler<GetTodoListsQuery, List<TodoList>>
{
    private readonly TodoListDbContext _context;

    public GetTodoListsQueryHandler(TodoListDbContext context)
    {
        _context = context;
    }

    public async Task<List<TodoList>> Handle(GetTodoListsQuery request, CancellationToken cancellationToken)
    {
        return await _context.TodoLists
            .AsNoTracking()
            .OrderBy(t => t.Title)
            .ToListAsync(cancellationToken);
    }
}
