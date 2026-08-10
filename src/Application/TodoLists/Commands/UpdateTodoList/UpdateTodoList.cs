using CleanArchitecture.Application.Common.Interfaces;

namespace CleanArchitecture.Application.TodoLists.Commands.UpdateTodoList;

public record UpdateTodoListCommand : IRequest
{
    public int Id { get; init; }

    public string? Title { get; init; }

    public string? Colour { get; init; }
}

public class UpdateTodoListCommandHandler : IRequestHandler<UpdateTodoListCommand>
{
    private readonly ITodoListService _todoListService;

    public UpdateTodoListCommandHandler(ITodoListService todoListService)
    {
        _todoListService = todoListService;
    }

    public async Task Handle(UpdateTodoListCommand request, CancellationToken cancellationToken)
    {
        await _todoListService.UpdateAsync(request.Id, request.Title, request.Colour, cancellationToken);
    }
}
