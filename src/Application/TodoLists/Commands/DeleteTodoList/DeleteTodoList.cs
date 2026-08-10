using CleanArchitecture.Application.Common.Interfaces;

namespace CleanArchitecture.Application.TodoLists.Commands.DeleteTodoList;

public record DeleteTodoListCommand(int Id) : IRequest;

public class DeleteTodoListCommandHandler : IRequestHandler<DeleteTodoListCommand>
{
    private readonly ITodoListServiceClient _todoListClient;

    public DeleteTodoListCommandHandler(ITodoListServiceClient todoListClient)
    {
        _todoListClient = todoListClient;
    }

    public async Task Handle(DeleteTodoListCommand request, CancellationToken cancellationToken)
    {
        await _todoListClient.DeleteTodoListAsync(request.Id, cancellationToken);
    }
}
