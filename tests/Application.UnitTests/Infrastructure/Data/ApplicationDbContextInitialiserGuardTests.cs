using CleanArchitecture.Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace CleanArchitecture.Application.UnitTests.Infrastructure.Data;

[TestFixture]
public class ApplicationDbContextInitialiserGuardTests
{
    private const string DefaultPassword = "Administrator1!";

    private static ApplicationDbContextInitialiser CreateInitialiser(string? adminPassword, string environment)
    {
        var configData = new Dictionary<string, string?>();
        if (adminPassword is not null)
            configData["Seed:AdminPassword"] = adminPassword;

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configData)
            .Build();

        var logger = new Mock<ILogger<ApplicationDbContextInitialiser>>().Object;

        // We only need the guard to fire before any DB/Identity calls, so we can pass
        // null for the heavy dependencies — the guard must throw before they are used.
        return new ApplicationDbContextInitialiser(
            logger,
            context: null!,
            userManager: null!,
            roleManager: null!,
            configuration: configuration,
            environment: environment);
    }

    [Test]
    public async Task TrySeedAsync_ThrowsInvalidOperationException_WhenDefaultPasswordUsedOutsideDevelopment()
    {
        // Arrange
        var initialiser = CreateInitialiser(DefaultPassword, "Production");

        // Act & Assert
        var ex = Assert.ThrowsAsync<InvalidOperationException>(
            async () => await initialiser.TrySeedAsync());

        Assert.That(ex!.Message, Does.Contain("Seed:AdminPassword").Or.Contain("default").Or.Contain("Administrator1!"),
            "Exception message should be descriptive about the misconfiguration.");
    }

    [Test]
    public void TrySeedAsync_ThrowsInvalidOperationException_WhenDefaultPasswordUsedInStaging()
    {
        // Arrange
        var initialiser = CreateInitialiser(DefaultPassword, "Staging");

        // Act & Assert
        Assert.ThrowsAsync<InvalidOperationException>(
            async () => await initialiser.TrySeedAsync());
    }

    [Test]
    public async Task TrySeedAsync_DoesNotThrowGuardException_WhenDefaultPasswordUsedInDevelopment()
    {
        // Arrange – in Development the default password is allowed (DB calls will fail
        // because context/userManager are null, but the guard itself must NOT throw).
        var initialiser = CreateInitialiser(DefaultPassword, "Development");

        // Act – we expect some exception from the missing DB dependencies,
        // but NOT an InvalidOperationException from the guard.
        InvalidOperationException? guardException = null;
        try
        {
            await initialiser.TrySeedAsync();
        }
        catch (InvalidOperationException ex)
        {
            guardException = ex;
        }
        catch
        {
            // Any other exception (NullReferenceException etc.) is expected and acceptable.
        }

        Assert.That(guardException, Is.Null,
            "Guard must not throw InvalidOperationException in Development environment.");
    }

    [Test]
    public async Task TrySeedAsync_DoesNotThrowGuardException_WhenCustomPasswordUsedInProduction()
    {
        // Arrange – a non-default password in Production should pass the guard.
        var initialiser = CreateInitialiser("MyStr0ng$ecret!", "Production");

        // Act – guard passes; NullReferenceException expected from missing DB deps.
        InvalidOperationException? guardException = null;
        try
        {
            await initialiser.TrySeedAsync();
        }
        catch (InvalidOperationException ex)
        {
            guardException = ex;
        }
        catch
        {
            // Any other exception (NullReferenceException etc.) is expected and acceptable.
        }

        Assert.That(guardException, Is.Null,
            "Guard must not throw when a custom password is configured.");
    }
}
