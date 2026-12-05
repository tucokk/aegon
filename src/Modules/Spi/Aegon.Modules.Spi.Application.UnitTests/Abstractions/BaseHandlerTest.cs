using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Spi.Application.UnitTests.Abstractions;

public abstract class BaseHandlerTest
{
    protected static TestDbContext CreateDbContext()
    {
        DbContextOptions<TestDbContext> options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase($"spi-{Guid.NewGuid()}")
            .Options;

        return new TestDbContext(options);
    }
}
