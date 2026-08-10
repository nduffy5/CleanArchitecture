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
    private readonly ITodoListServiceClient _todoListClient;

    public UpdateTodoListCommandHandler(ITodoListServiceClient todoListClient)
    {
        _todoListClient = todoListClient;
    }

    public async Task Handle(UpdateTodoListCommand request, CancellationToken cancellationToken)
    {
        await _todoListClient.UpdateTodoListAsync(request.Id, request.Title, cancellationToken);
    }
}
