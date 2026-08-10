namespace CleanArchitecture.Application.Common.Interfaces;

public interface ITodoListServiceClient
{
    Task<int> CreateTodoListAsync(CreateTodoListRequest request, CancellationToken cancellationToken = default);
}

public record CreateTodoListRequest(string? Title, string? Colour);
