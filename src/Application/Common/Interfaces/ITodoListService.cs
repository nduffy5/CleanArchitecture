using CleanArchitecture.Application.TodoLists.Queries.GetTodos;
using CleanArchitecture.Domain.Entities;

namespace CleanArchitecture.Application.Common.Interfaces;

/// <summary>
/// Interface for the external TodoList service.
/// The monolith delegates TodoList operations to this service.
/// </summary>
public interface ITodoListService
{
    Task<int> CreateAsync(string? title, string? colour, CancellationToken cancellationToken);

    Task UpdateAsync(int id, string? title, string? colour, CancellationToken cancellationToken);

    Task DeleteAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<TodoListDto>> GetAllAsync(CancellationToken cancellationToken);

    Task<bool> TitleExistsAsync(string title, CancellationToken cancellationToken);

    Task<bool> TitleExistsExcludingAsync(int id, string title, CancellationToken cancellationToken);
}
