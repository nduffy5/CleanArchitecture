using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.TodoLists.Queries.GetTodos;

namespace CleanArchitecture.Infrastructure.TodoLists;

/// <summary>
/// Adapter that delegates TodoList operations to the external TodoListService.
/// This is a placeholder implementation — replace with an HTTP client or gRPC call
/// to the actual TodoListService microservice.
/// </summary>
public class TodoListServiceAdapter : ITodoListService
{
    public Task<int> CreateAsync(string? title, string? colour, CancellationToken cancellationToken)
    {
        throw new NotImplementedException("TodoList operations are handled by the external TodoListService.");
    }

    public Task UpdateAsync(int id, string? title, string? colour, CancellationToken cancellationToken)
    {
        throw new NotImplementedException("TodoList operations are handled by the external TodoListService.");
    }

    public Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        throw new NotImplementedException("TodoList operations are handled by the external TodoListService.");
    }

    public Task<IReadOnlyList<TodoListDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        throw new NotImplementedException("TodoList operations are handled by the external TodoListService.");
    }

    public Task<bool> TitleExistsAsync(string title, CancellationToken cancellationToken)
    {
        throw new NotImplementedException("TodoList operations are handled by the external TodoListService.");
    }

    public Task<bool> TitleExistsExcludingAsync(int id, string title, CancellationToken cancellationToken)
    {
        throw new NotImplementedException("TodoList operations are handled by the external TodoListService.");
    }
}
