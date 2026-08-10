namespace TodoListService.Application.Queries.GetTodos;

public class TodosVm
{
    public IReadOnlyCollection<TodoListDto> Lists { get; init; } = [];
}
