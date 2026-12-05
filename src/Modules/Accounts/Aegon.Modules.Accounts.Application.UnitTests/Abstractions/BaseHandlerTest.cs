using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.Application.UnitTests.Abstractions;

public abstract class BaseHandlerTest
{
    protected static TestDbContext CreateDbContext()
    {
        DbContextOptions<TestDbContext> options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase($"accounts-{Guid.NewGuid()}")
            .Options;

        return new TestDbContext(options);
    }
}
