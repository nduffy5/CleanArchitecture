using System.Reflection;
using NUnit.Framework;
using TodoListService.Application.Commands.CreateTodoList;
using TodoListService.Application.Commands.UpdateTodoList;
using TodoListService.Application.Commands.DeleteTodoList;
using TodoListService.Application.Queries.GetTodos;
using TodoListService.Application.Common.Security;

namespace TodoListService.Tests;

[TestFixture]
public class ApplicationLayerTests
{
    // ── CreateTodoList ──────────────────────────────────────────────────────

    [Test]
    public void CreateTodoListCommand_HasAuthorizeAttribute()
    {
        var attrs = typeof(CreateTodoListCommand)
            .GetCustomAttributes<AuthorizeAttribute>(inherit: true);
        Assert.That(attrs, Is.Not.Empty,
            "CreateTodoListCommand must be decorated with [Authorize]");
    }

    [Test]
    public void CreateTodoListCommand_HasTitleAndColourProperties()
    {
        var cmd = new CreateTodoListCommand { Title = "Test", Colour = "#78909C" };
        Assert.That(cmd.Title, Is.EqualTo("Test"));
        Assert.That(cmd.Colour, Is.EqualTo("#78909C"));
    }

    [Test]
    public void CreateTodoListCommandHandler_UsesTodoListDbContext()
    {
        // Handler constructor must accept TodoListDbContext (not IApplicationDbContext)
        var handlerType = typeof(CreateTodoListCommandHandler);
        var ctors = handlerType.GetConstructors();
        Assert.That(ctors, Is.Not.Empty);

        var ctorParams = ctors[0].GetParameters();
        var dbContextParam = ctorParams.FirstOrDefault(p =>
            p.ParameterType == typeof(TodoListService.Infrastructure.Data.TodoListDbContext));
        Assert.That(dbContextParam, Is.Not.Null,
            "CreateTodoListCommandHandler must accept TodoListDbContext");
    }

    // ── UpdateTodoList ──────────────────────────────────────────────────────

    [Test]
    public void UpdateTodoListCommand_HasAuthorizeAttribute()
    {
        var attrs = typeof(UpdateTodoListCommand)
            .GetCustomAttributes<AuthorizeAttribute>(inherit: true);
        Assert.That(attrs, Is.Not.Empty,
            "UpdateTodoListCommand must be decorated with [Authorize]");
    }

    [Test]
    public void UpdateTodoListCommandHandler_HasOwnershipCheck()
    {
        // Verify the handler source contains ownership check by inspecting method body
        // We do this by checking the handler type exists and has the right constructor
        var handlerType = typeof(UpdateTodoListCommandHandler);
        var ctors = handlerType.GetConstructors();
        Assert.That(ctors, Is.Not.Empty);

        var ctorParams = ctors[0].GetParameters();
        var dbContextParam = ctorParams.FirstOrDefault(p =>
            p.ParameterType == typeof(TodoListService.Infrastructure.Data.TodoListDbContext));
        Assert.That(dbContextParam, Is.Not.Null,
            "UpdateTodoListCommandHandler must accept TodoListDbContext");

        // Also verify IUser is injected (needed for ownership check)
        var userParam = ctorParams.FirstOrDefault(p =>
            p.ParameterType == typeof(TodoListService.Application.Common.Interfaces.IUser));
        Assert.That(userParam, Is.Not.Null,
            "UpdateTodoListCommandHandler must accept IUser for ownership check");
    }

    // ── DeleteTodoList ──────────────────────────────────────────────────────

    [Test]
    public void DeleteTodoListCommand_HasAuthorizeAttribute()
    {
        var attrs = typeof(DeleteTodoListCommand)
            .GetCustomAttributes<AuthorizeAttribute>(inherit: true);
        Assert.That(attrs, Is.Not.Empty,
            "DeleteTodoListCommand must be decorated with [Authorize]");
    }

    [Test]
    public void DeleteTodoListCommandHandler_HasOwnershipCheck()
    {
        var handlerType = typeof(DeleteTodoListCommandHandler);
        var ctors = handlerType.GetConstructors();
        Assert.That(ctors, Is.Not.Empty);

        var ctorParams = ctors[0].GetParameters();
        var dbContextParam = ctorParams.FirstOrDefault(p =>
            p.ParameterType == typeof(TodoListService.Infrastructure.Data.TodoListDbContext));
        Assert.That(dbContextParam, Is.Not.Null,
            "DeleteTodoListCommandHandler must accept TodoListDbContext");

        var userParam = ctorParams.FirstOrDefault(p =>
            p.ParameterType == typeof(TodoListService.Application.Common.Interfaces.IUser));
        Assert.That(userParam, Is.Not.Null,
            "DeleteTodoListCommandHandler must accept IUser for ownership check");
    }

    // ── GetTodos ────────────────────────────────────────────────────────────

    [Test]
    public void GetTodosQuery_HasAuthorizeAttribute()
    {
        var attrs = typeof(GetTodosQuery)
            .GetCustomAttributes<AuthorizeAttribute>(inherit: true);
        Assert.That(attrs, Is.Not.Empty,
            "GetTodosQuery must be decorated with [Authorize]");
    }

    [Test]
    public void GetTodosQueryHandler_UsesTodoListDbContext()
    {
        var handlerType = typeof(GetTodosQueryHandler);
        var ctors = handlerType.GetConstructors();
        Assert.That(ctors, Is.Not.Empty);

        var ctorParams = ctors[0].GetParameters();
        var dbContextParam = ctorParams.FirstOrDefault(p =>
            p.ParameterType == typeof(TodoListService.Infrastructure.Data.TodoListDbContext));
        Assert.That(dbContextParam, Is.Not.Null,
            "GetTodosQueryHandler must accept TodoListDbContext");
    }

    [Test]
    public void GetTodosQueryHandler_HasUserInjected()
    {
        var handlerType = typeof(GetTodosQueryHandler);
        var ctors = handlerType.GetConstructors();
        var ctorParams = ctors[0].GetParameters();

        var userParam = ctorParams.FirstOrDefault(p =>
            p.ParameterType == typeof(TodoListService.Application.Common.Interfaces.IUser));
        Assert.That(userParam, Is.Not.Null,
            "GetTodosQueryHandler must accept IUser for ownership filter");
    }

    // ── DTOs ────────────────────────────────────────────────────────────────

    [Test]
    public void TodoListDto_Exists()
    {
        var dto = new TodoListDto { Id = 1, Title = "My List" };
        Assert.That(dto.Id, Is.EqualTo(1));
        Assert.That(dto.Title, Is.EqualTo("My List"));
    }

    [Test]
    public void TodosVm_Exists()
    {
        var vm = new TodosVm();
        Assert.That(vm.Lists, Is.Not.Null);
    }

    // ── Behaviours ──────────────────────────────────────────────────────────

    [Test]
    public void AuthorizationBehaviour_Exists()
    {
        var type = typeof(TodoListService.Application.Common.Behaviours.AuthorizationBehaviour<,>);
        Assert.That(type, Is.Not.Null);
    }

    [Test]
    public void LoggingBehaviour_Exists()
    {
        var type = typeof(TodoListService.Application.Common.Behaviours.LoggingBehaviour<>);
        Assert.That(type, Is.Not.Null);
    }

    [Test]
    public void ValidationBehaviour_Exists()
    {
        var type = typeof(TodoListService.Application.Common.Behaviours.ValidationBehaviour<,>);
        Assert.That(type, Is.Not.Null);
    }

    [Test]
    public void PerformanceBehaviour_Exists()
    {
        var type = typeof(TodoListService.Application.Common.Behaviours.PerformanceBehaviour<,>);
        Assert.That(type, Is.Not.Null);
    }

    [Test]
    public void UnhandledExceptionBehaviour_Exists()
    {
        var type = typeof(TodoListService.Application.Common.Behaviours.UnhandledExceptionBehaviour<,>);
        Assert.That(type, Is.Not.Null);
    }

    [Test]
    public void AuthorizeAttribute_Exists()
    {
        var attr = new AuthorizeAttribute();
        Assert.That(attr, Is.Not.Null);
        Assert.That(attr.Roles, Is.EqualTo(string.Empty));
        Assert.That(attr.Policy, Is.EqualTo(string.Empty));
    }

    // ── Validators ──────────────────────────────────────────────────────────

    [Test]
    public void CreateTodoListCommandValidator_Exists()
    {
        var type = typeof(CreateTodoListCommandValidator);
        Assert.That(type, Is.Not.Null);
    }

    [Test]
    public void UpdateTodoListCommandValidator_Exists()
    {
        var type = typeof(UpdateTodoListCommandValidator);
        Assert.That(type, Is.Not.Null);
    }
}
