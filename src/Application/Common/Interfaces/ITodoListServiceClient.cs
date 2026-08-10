using CleanArchitecture.Application.TodoLists.Queries.GetTodos;

namespace CleanArchitecture.Application.Common.Interfaces;

/// <summary>
/// Abstraction for calling the TodoList service.
/// The Application layer depends on this interface; the Infrastructure layer provides the HTTP implementation.
/// </summary>
public interface ITodoListServiceClient
{
    /// <summary>Creates a new todo list and returns its generated identifier.</summary>
    Task<int> CreateTodoListAsync(string title, CancellationToken ct);

    /// <summary>Updates the title of an existing todo list.</summary>
    Task UpdateTodoListAsync(int id, string title, CancellationToken ct);

    /// <summary>Deletes a todo list by its identifier.</summary>
    Task DeleteTodoListAsync(int id, CancellationToken ct);

    /// <summary>Retrieves the full todos view model.</summary>
    Task<TodosVm> GetTodosAsync(CancellationToken ct);
}
