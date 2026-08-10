using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Security;

namespace CleanArchitecture.Application.TodoLists.Queries.GetTodos;

[Authorize]
public record GetTodosQuery : IRequest<TodosVm>;

public class GetTodosQueryHandler : IRequestHandler<GetTodosQuery, TodosVm>
{
    private readonly ITodoListServiceClient _todoListClient;

    public GetTodosQueryHandler(ITodoListServiceClient todoListClient)
    {
        _todoListClient = todoListClient;
    }

    public async Task<TodosVm> Handle(GetTodosQuery request, CancellationToken cancellationToken)
    {
        return await _todoListClient.GetTodosAsync(cancellationToken);
    }
}
