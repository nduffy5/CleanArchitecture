namespace TodoListService.Application.Queries.GetTodos;

public class TodoListDto
{
    public int Id { get; init; }

    public string? Title { get; init; }

    public string? Colour { get; init; }

    /// <summary>
    /// Item IDs only — full item details live in the monolith.
    /// </summary>
    public IReadOnlyCollection<int> ItemIds { get; init; } = [];
}
