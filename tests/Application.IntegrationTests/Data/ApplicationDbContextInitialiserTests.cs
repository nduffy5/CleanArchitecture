using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Infrastructure.Data;
using CleanArchitecture.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CleanArchitecture.Application.IntegrationTests.Data;

/// <summary>
/// Tests for <see cref="ApplicationDbContextInitialiser"/> verifying that
/// destructive database operations are not performed outside of Development.
/// </summary>
[TestFixture]
public class ApplicationDbContextInitialiserTests
{
    /// <summary>
    /// Verifies that <see cref="ApplicationDbContextInitialiser.InitialiseAsync"/> does NOT
    /// call <c>EnsureDeletedAsync</c> when the environment is Production.
    ///
    /// This test is intentionally RED until the environment guard is added to
    /// <see cref="ApplicationDbContextInitialiser.InitialiseAsync"/>.
    ///
    /// Strategy: use a real SQLite database, seed a record before calling
    /// <c>InitialiseAsync()</c>, then assert the record still exists afterwards.
    /// If <c>EnsureDeletedAsync</c> is called the database (and its data) will be
    /// destroyed, causing the assertion to fail.
    /// </summary>
    [Test]
    public async Task EnsureDeletedNotCalledInProduction()
    {
        // Arrange – create a unique on-disk SQLite database so the test is
        // isolated from other tests that may run in parallel.
        var dbName = $"test-production-{Guid.NewGuid()}.db";
        var connectionString = $"Data Source={dbName}";

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connectionString)
            .Options;

        try
        {
            // Create the schema and seed a sentinel record.
            await using (var seedContext = new ApplicationDbContext(options))
            {
                await seedContext.Database.EnsureCreatedAsync();
                seedContext.TodoLists.Add(new TodoList { Title = "Sentinel list" });
                await seedContext.SaveChangesAsync();
            }

            // Build the dependencies required by ApplicationDbContextInitialiser.
            // We use a fresh context instance (same connection string → same file).
            await using var context = new ApplicationDbContext(options);

            var userStore = new UserStore<ApplicationUser>(context);
#pragma warning disable CS8625 // Cannot convert null literal to non-nullable reference type
            var userManager = new UserManager<ApplicationUser>(
                userStore,
                optionsAccessor: null,
                passwordHasher: new PasswordHasher<ApplicationUser>(),
                userValidators: Array.Empty<IUserValidator<ApplicationUser>>(),
                passwordValidators: Array.Empty<IPasswordValidator<ApplicationUser>>(),
                keyNormalizer: new UpperInvariantLookupNormalizer(),
                errors: new IdentityErrorDescriber(),
                services: null,
                logger: NullLogger<UserManager<ApplicationUser>>.Instance);
#pragma warning restore CS8625

            var roleStore = new RoleStore<IdentityRole>(context);
            var roleManager = new RoleManager<IdentityRole>(
                roleStore,
                roleValidators: Array.Empty<IRoleValidator<IdentityRole>>(),
                keyNormalizer: new UpperInvariantLookupNormalizer(),
                errors: new IdentityErrorDescriber(),
                logger: NullLogger<RoleManager<IdentityRole>>.Instance);

            var logger = NullLogger<ApplicationDbContextInitialiser>.Instance;

            var initialiser = new ApplicationDbContextInitialiser(logger, context, userManager, roleManager);

            // Act – call InitialiseAsync() simulating a Production environment.
            // The initialiser currently has no environment awareness, so it will
            // unconditionally call EnsureDeletedAsync() and wipe the database.
            await initialiser.InitialiseAsync();

            // Assert – the sentinel record must still exist, proving that
            // EnsureDeletedAsync was NOT invoked.
            // This assertion FAILS with the current implementation (no guard),
            // making this a valid red test.
            await using var verifyContext = new ApplicationDbContext(options);
            var count = await verifyContext.TodoLists.CountAsync();

            Assert.That(count, Is.GreaterThan(0),
                "EnsureDeletedAsync must not be called in a Production environment. " +
                "The sentinel TodoList record was destroyed, which means EnsureDeletedAsync was invoked.");
        }
        finally
        {
            // Cleanup the SQLite database file.
            if (File.Exists(dbName))
                File.Delete(dbName);
        }
    }
}
