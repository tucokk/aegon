using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Aegon.Modules.Example.Infrastructure.Database;

namespace Aegon.Api.Extensions;

internal static class MigrationExtensions
{
    internal static void ApplyMigrations(this IApplicationBuilder app)
    {
        using IServiceScope scope = app.ApplicationServices.CreateScope();

        ApplyMigration<ExampleDbContext>(scope);
    }

    private static void ApplyMigration<TDbContext>(this IServiceScope scope)
        where TDbContext : DbContext
    {
        using TDbContext context = scope.ServiceProvider.GetRequiredService<TDbContext>();

        context.Database.Migrate();
    }
}
