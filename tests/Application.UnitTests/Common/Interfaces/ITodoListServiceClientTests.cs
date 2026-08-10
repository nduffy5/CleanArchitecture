using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.TodoLists.Queries.GetTodos;
using NUnit.Framework;
using System.Reflection;

namespace CleanArchitecture.Application.UnitTests.Common.Interfaces;

[TestFixture]
public class ITodoListServiceClientTests
{
    private readonly Type _interfaceType = typeof(ITodoListServiceClient);

    [Test]
    public void ITodoListServiceClient_ShouldExist()
    {
        Assert.That(_interfaceType, Is.Not.Null);
        Assert.That(_interfaceType.IsInterface, Is.True);
    }

    [Test]
    public void ITodoListServiceClient_ShouldHaveCreateTodoListAsync()
    {
        var method = _interfaceType.GetMethod("CreateTodoListAsync",
            new[] { typeof(string), typeof(CancellationToken) });

        Assert.That(method, Is.Not.Null, "CreateTodoListAsync(string title, CancellationToken ct) method should exist");
        Assert.That(method!.ReturnType, Is.EqualTo(typeof(Task<int>)),
            "CreateTodoListAsync should return Task<int>");
    }

    [Test]
    public void ITodoListServiceClient_ShouldHaveUpdateTodoListAsync()
    {
        var method = _interfaceType.GetMethod("UpdateTodoListAsync",
            new[] { typeof(int), typeof(string), typeof(CancellationToken) });

        Assert.That(method, Is.Not.Null, "UpdateTodoListAsync(int id, string title, CancellationToken ct) method should exist");
        Assert.That(method!.ReturnType, Is.EqualTo(typeof(Task)),
            "UpdateTodoListAsync should return Task");
    }

    [Test]
    public void ITodoListServiceClient_ShouldHaveDeleteTodoListAsync()
    {
        var method = _interfaceType.GetMethod("DeleteTodoListAsync",
            new[] { typeof(int), typeof(CancellationToken) });

        Assert.That(method, Is.Not.Null, "DeleteTodoListAsync(int id, CancellationToken ct) method should exist");
        Assert.That(method!.ReturnType, Is.EqualTo(typeof(Task)),
            "DeleteTodoListAsync should return Task");
    }

    [Test]
    public void ITodoListServiceClient_ShouldHaveGetTodosAsync()
    {
        var method = _interfaceType.GetMethod("GetTodosAsync",
            new[] { typeof(CancellationToken) });

        Assert.That(method, Is.Not.Null, "GetTodosAsync(CancellationToken ct) method should exist");
        Assert.That(method!.ReturnType, Is.EqualTo(typeof(Task<TodosVm>)),
            "GetTodosAsync should return Task<TodosVm>");
    }

    [Test]
    public void ITodoListServiceClient_ShouldBeInApplicationLayer()
    {
        Assert.That(_interfaceType.Namespace,
            Is.EqualTo("CleanArchitecture.Application.Common.Interfaces"),
            "Interface should be in the Application.Common.Interfaces namespace");
    }

    [Test]
    public void ApplicationAssembly_ShouldNotReferenceHttpClient()
    {
        var assembly = _interfaceType.Assembly;
        var referencedAssemblies = assembly.GetReferencedAssemblies();

        var httpAssemblies = referencedAssemblies
            .Where(a => a.Name != null &&
                        (a.Name.Contains("System.Net.Http") || a.Name.Contains("HttpClient")))
            .ToList();

        Assert.That(httpAssemblies, Is.Empty,
            $"Application assembly should not reference System.Net.Http. Found: {string.Join(", ", httpAssemblies.Select(a => a.Name))}");
    }
}
