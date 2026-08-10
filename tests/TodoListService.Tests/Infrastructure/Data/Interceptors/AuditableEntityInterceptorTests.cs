using System.Reflection;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NUnit.Framework;
using TodoListService.Infrastructure.Data.Interceptors;

namespace TodoListService.Tests.Infrastructure.Data.Interceptors;

[TestFixture]
public class AuditableEntityInterceptorTests
{
    [Test]
    public void AuditableEntityInterceptor_ShouldExist()
    {
        // Arrange & Act
        var type = typeof(AuditableEntityInterceptor);

        // Assert
        Assert.That(type, Is.Not.Null, "AuditableEntityInterceptor class should exist");
    }

    [Test]
    public void AuditableEntityInterceptor_ShouldInherit_SaveChangesInterceptor()
    {
        // Arrange & Act
        var baseType = typeof(AuditableEntityInterceptor).BaseType;

        // Assert
        Assert.That(baseType, Is.EqualTo(typeof(SaveChangesInterceptor)),
            "AuditableEntityInterceptor should inherit from SaveChangesInterceptor");
    }

    [Test]
    public void AuditableEntityInterceptor_ShouldHave_UpdateEntitiesMethod()
    {
        // Arrange & Act
        var method = typeof(AuditableEntityInterceptor).GetMethod("UpdateEntities",
            BindingFlags.Public | BindingFlags.Instance);

        // Assert
        Assert.That(method, Is.Not.Null, "AuditableEntityInterceptor should have a public UpdateEntities method");
    }

    [Test]
    public void AuditableEntityInterceptor_ShouldHave_SavingChangesOverride()
    {
        // Arrange & Act
        var method = typeof(AuditableEntityInterceptor).GetMethod("SavingChanges",
            BindingFlags.Public | BindingFlags.Instance);

        // Assert
        Assert.That(method, Is.Not.Null, "AuditableEntityInterceptor should override SavingChanges");
    }

    [Test]
    public void AuditableEntityInterceptor_ShouldHave_SavingChangesAsyncOverride()
    {
        // Arrange & Act
        var method = typeof(AuditableEntityInterceptor).GetMethod("SavingChangesAsync",
            BindingFlags.Public | BindingFlags.Instance);

        // Assert
        Assert.That(method, Is.Not.Null, "AuditableEntityInterceptor should override SavingChangesAsync");
    }
}
