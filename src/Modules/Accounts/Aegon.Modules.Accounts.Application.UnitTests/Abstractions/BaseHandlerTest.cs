using Aegon.Modules.Accounts.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.Application.UnitTests.Abstractions;

public abstract class BaseHandlerTest
{
    /// <summary>
    /// Uses the module's real <see cref="AccountsDbContext"/> (same mapping as production) on the in-memory
    /// provider, so the value objects are not mapped a second time just for tests.
    /// </summary>
    protected static AccountsDbContext CreateDbContext()
    {
        DbContextOptions<AccountsDbContext> options = new DbContextOptionsBuilder<AccountsDbContext>()
            .UseInMemoryDatabase($"accounts-{Guid.NewGuid()}")
            .Options;

        return new AccountsDbContext(options);
    }
}
