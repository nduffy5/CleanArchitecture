using CleanArchitecture.Application.TodoLists.Queries.GetTodos;

namespace CleanArchitecture.Application.Common.Interfaces;

public interface ITodoListServiceClient
{
    Task<int> CreateTodoListAsync(string? title, CancellationToken cancellationToken);

    Task UpdateTodoListAsync(int id, string? title, CancellationToken cancellationToken);

    Task DeleteTodoListAsync(int id, CancellationToken cancellationToken);

    Task<TodosVm> GetTodosAsync(CancellationToken cancellationToken);
}
