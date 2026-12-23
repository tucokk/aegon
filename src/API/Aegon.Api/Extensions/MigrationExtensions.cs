using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Example.Infrastructure.Database;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Aegon.Modules.Spi.Infrastructure.Database;

namespace Aegon.Api.Extensions;

internal static class MigrationExtensions
{
    internal static void ApplyMigrations(this IApplicationBuilder app)
    {
        using IServiceScope scope = app.ApplicationServices.CreateScope();

        ApplyMigration<ExampleDbContext>(scope);
        ApplyMigration<AccountsDbContext>(scope);
        ApplyMigration<BacenDbContext>(scope);
        ApplyMigration<SpiDbContext>(scope);
    }

    private static void ApplyMigration<TDbContext>(this IServiceScope scope)
        where TDbContext : DbContext
    {
        using TDbContext context = scope.ServiceProvider.GetRequiredService<TDbContext>();

        context.Database.Migrate();
    }
}
