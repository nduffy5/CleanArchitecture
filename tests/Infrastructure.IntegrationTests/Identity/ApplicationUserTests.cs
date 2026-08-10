using CleanArchitecture.Infrastructure.Identity;

namespace CleanArchitecture.Infrastructure.IntegrationTests.Identity;

public class ApplicationUserTests
{
    [Test]
    public void RequirePasswordChange_DefaultsToFalse()
    {
        // Arrange & Act
        var user = new ApplicationUser();

        // Assert
        Assert.That(user.RequirePasswordChange, Is.False);
    }

    [Test]
    public void RequirePasswordChange_CanBeSetToTrue()
    {
        // Arrange
        var user = new ApplicationUser();

        // Act
        user.RequirePasswordChange = true;

        // Assert
        Assert.That(user.RequirePasswordChange, Is.True);
    }
}
