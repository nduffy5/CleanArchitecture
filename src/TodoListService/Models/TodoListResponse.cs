namespace TodoListService.Models;

public record TodoListResponse(int Id, string Title, string OwnerId, DateTimeOffset Created);
