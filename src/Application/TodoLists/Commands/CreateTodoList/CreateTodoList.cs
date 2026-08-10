using CleanArchitecture.Application.Common.Interfaces;

namespace CleanArchitecture.Application.TodoLists.Commands.CreateTodoList;

public record CreateTodoListCommand : IRequest<int>
{
    public string? Title { get; init; }

    public string? Colour { get; init; }
}

public class CreateTodoListCommandHandler : IRequestHandler<CreateTodoListCommand, int>
{
    private readonly ITodoListService _todoListService;

    public CreateTodoListCommandHandler(ITodoListService todoListService)
    {
        _todoListService = todoListService;
    }

    public async Task<int> Handle(CreateTodoListCommand request, CancellationToken cancellationToken)
    {
        return await _todoListService.CreateAsync(request.Title, request.Colour, cancellationToken);
    }
}
