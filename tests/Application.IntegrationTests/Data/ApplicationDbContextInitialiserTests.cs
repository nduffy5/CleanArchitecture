using CleanArchitecture.Infrastructure.Data;
using CleanArchitecture.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Shouldly;

namespace CleanArchitecture.Application.IntegrationTests.Data;

[TestFixture]
public class ApplicationDbContextInitialiserTests
{
    private ServiceProvider _serviceProvider = null!;
    private ApplicationDbContext _dbContext = null!;
    private UserManager<ApplicationUser> _userManager = null!;
    private RoleManager<IdentityRole> _roleManager = null!;

    [SetUp]
    public void SetUp()
    {
        var services = new ServiceCollection();

        // Use a unique in-memory SQLite database per test run
        var dbName = $"TestDb_{Guid.NewGuid()}";
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlite($"DataSource=file:{dbName}?mode=memory&cache=shared"));

        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        _serviceProvider = services.BuildServiceProvider();

        _dbContext = _serviceProvider.GetRequiredService<ApplicationDbContext>();
        _dbContext.Database.EnsureCreated();

        _userManager = _serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        _roleManager = _serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    }

    [TearDown]
    public async Task TearDown()
    {
        await _dbContext.Database.EnsureDeletedAsync();
        _userManager.Dispose();
        _roleManager.Dispose();
        _dbContext.Dispose();
        await _serviceProvider.DisposeAsync();
    }

    /// <summary>
    /// This test verifies that <see cref="ApplicationDbContextInitialiser.TrySeedAsync"/> does NOT
    /// create the administrator account when the host environment is not Development.
    ///
    /// It is intentionally RED (failing) until a guard is added to <c>TrySeedAsync()</c> that
    /// checks <c>IHostEnvironment.IsDevelopment()</c> before seeding.
    /// </summary>
    [Test]
    public async Task SeederSkippedOutsideDevelopment_WhenEnvironmentIsProduction_DoesNotCreateAdministratorAccount()
    {
        // Arrange – mock a Production environment
        var productionEnvironment = new Mock<IHostEnvironment>();
        productionEnvironment.Setup(e => e.EnvironmentName).Returns("Production");

        var logger = NullLogger<ApplicationDbContextInitialiser>.Instance;

        // The constructor currently takes 4 parameters (no IHostEnvironment).
        // Once the guard is implemented the constructor will accept IHostEnvironment as a 5th parameter.
        // Until then this test exercises the existing 4-parameter constructor and asserts the
        // desired post-condition: no administrator user should exist after seeding in Production.
        var initialiser = new ApplicationDbContextInitialiser(
            logger,
            _dbContext,
            _userManager,
            _roleManager,
            productionEnvironment.Object);

        // Act
        await initialiser.TrySeedAsync();

        // Assert: no administrator user should have been created in a non-Development environment.
        // This assertion FAILS with the current implementation because TrySeedAsync() creates the
        // administrator unconditionally.  It will pass once the environment guard is in place.
        var adminUser = await _userManager.FindByNameAsync("administrator@localhost");
        adminUser.ShouldBeNull(
            "The seeder should not create the administrator account outside of the Development environment.");
    }
}
