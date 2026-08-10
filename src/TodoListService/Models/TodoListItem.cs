namespace TodoListService.Models;

public class TodoListItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public DateTimeOffset Created { get; set; }
}
