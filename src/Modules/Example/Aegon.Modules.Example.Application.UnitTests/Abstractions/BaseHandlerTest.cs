using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Example.Application.UnitTests.Abstractions;

public abstract class BaseHandlerTest
{
    protected static TestDbContext CreateDbContext()
    {
        DbContextOptions<TestDbContext> options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase($"example-{Guid.NewGuid()}")
            .Options;

        return new TestDbContext(options);
    }
}
