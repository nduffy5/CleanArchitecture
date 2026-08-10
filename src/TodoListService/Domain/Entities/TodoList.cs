namespace TodoListService.Domain.Entities;

public class TodoList
{
    public int Id { get; set; }

    public string? Title { get; set; }

    public string? Colour { get; set; }

    public DateTimeOffset Created { get; set; }

    public string? CreatedBy { get; set; }

    public DateTimeOffset LastModified { get; set; }

    public string? LastModifiedBy { get; set; }
}
