using TodoListService.Domain.Common;
using TodoListService.Domain.ValueObjects;

namespace TodoListService.Domain.Entities;

/// <summary>
/// TodoList domain entity for the TodoListService.
/// The navigation property to TodoItem entities has been intentionally removed —
/// the relationship is severed at the domain boundary. TodoList only exposes
/// IReadOnlyCollection&lt;int&gt; TodoItemIds to reference items by identity.
/// </summary>
public class TodoList : BaseAuditableEntity
{
    public string? Title { get; set; }

    public Colour Colour { get; set; } = Colour.Grey;

    private readonly List<int> _todoItemIds = new();

    /// <summary>
    /// The IDs of TodoItems that belong to this list.
    /// Item details are owned by the monolith; this service only tracks membership by ID.
    /// </summary>
    public IReadOnlyCollection<int> TodoItemIds => _todoItemIds.AsReadOnly();
}
