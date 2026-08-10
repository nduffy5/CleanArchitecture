using CleanArchitecture.Application.Common.Interfaces;

namespace CleanArchitecture.Application.TodoLists.Commands.CreateTodoList;

public record CreateTodoListCommand : IRequest<int>
{
    public string? Title { get; init; }

    public string? Colour { get; init; }
}

public class CreateTodoListCommandHandler : IRequestHandler<CreateTodoListCommand, int>
{
    private readonly ITodoListServiceClient _todoListClient;

    public CreateTodoListCommandHandler(ITodoListServiceClient todoListClient)
    {
        _todoListClient = todoListClient;
    }

    public async Task<int> Handle(CreateTodoListCommand request, CancellationToken cancellationToken)
    {
        return await _todoListClient.CreateTodoListAsync(request.Title, cancellationToken);
    }
}
