using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Customers;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aegon.Modules.Accounts.IntegrationTests.Persistence;

public sealed class SoftDeleteTests(IntegrationTestWebAppFactory factory) : PersistenceTestBase(factory)
{
    [Fact]
    public async Task DeletedAccount_Should_BeHiddenFromQueries_UnlessFiltersAreIgnored()
    {
        // Arrange
        Guid accountId = await SeedAccountAsync();
        await MarkAsDeletedAsync("accounts", accountId);

        using IServiceScope scope = CreateScope();
        AccountsDbContext db = Db(scope);

        // Act
        bool visible = await db.Accounts.AnyAsync(a => a.Id == accountId);
        Account? byFind = await db.Accounts.FirstOrDefaultAsync(a => a.Id == accountId);
        Account? ignoringFilters = await db.Accounts.IgnoreQueryFilters().FirstOrDefaultAsync(a => a.Id == accountId);

        // Assert
        visible.ShouldBeFalse();
        byFind.ShouldBeNull();
        ignoringFilters.ShouldNotBeNull();
        ignoringFilters.Deleted.ShouldBeTrue();
    }

    [Fact]
    public async Task DeletedCustomer_Should_BeHiddenFromQueries_UnlessFiltersAreIgnored()
    {
        // Arrange
        Guid accountId = await SeedAccountAsync();
        Guid customerId = await ReadCustomerIdAsync(accountId);
        await MarkAsDeletedAsync("customers", customerId);

        using IServiceScope scope = CreateScope();
        AccountsDbContext db = Db(scope);

        // Act
        bool visible = await db.Customers.AnyAsync(c => c.Id == customerId);
        bool visibleIgnoringFilters = await db.Customers.IgnoreQueryFilters().AnyAsync(c => c.Id == customerId);

        // Assert
        visible.ShouldBeFalse();
        visibleIgnoringFilters.ShouldBeTrue();
    }

    [Fact]
    public async Task ActiveAccount_Should_StayVisible_AndDefaultToNotDeleted()
    {
        // Arrange
        Guid accountId = await SeedAccountAsync();

        using IServiceScope scope = CreateScope();

        // Act
        Account? account = await Db(scope).Accounts.FirstOrDefaultAsync(a => a.Id == accountId);

        // Assert
        account.ShouldNotBeNull();
        account.Deleted.ShouldBeFalse();
    }

    private async Task MarkAsDeletedAsync(string table, Guid id)
    {
        using IServiceScope scope = CreateScope();

        // The domain has no delete operation yet, so the flag is set directly in the table.
        int affected = await Db(scope).Database.ExecuteSqlRawAsync(
            $"UPDATE accounts.{table} SET deleted = true WHERE id = {{0}}", id);

        affected.ShouldBe(1);
    }

    private async Task<Guid> ReadCustomerIdAsync(Guid accountId)
    {
        using IServiceScope scope = CreateScope();

        return await Db(scope).Accounts
            .Where(a => a.Id == accountId)
            .Select(a => a.CustomerId)
            .SingleAsync();
    }
}
