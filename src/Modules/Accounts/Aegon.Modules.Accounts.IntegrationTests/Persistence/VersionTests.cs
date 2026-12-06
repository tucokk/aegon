using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aegon.Modules.Accounts.IntegrationTests.Persistence;

public sealed class VersionTests(IntegrationTestWebAppFactory factory) : PersistenceTestBase(factory)
{
    [Fact]
    public async Task Version_Should_StartAtZero_AndIncrementOnEachUpdate()
    {
        Guid accountId = await SeedAccountAsync();
        long initial = await ReadVersionAsync(accountId);

        for (int i = 0; i < 2; i++)
        {
            using IServiceScope scope = CreateScope();
            AccountsDbContext db = Db(scope);
            Account account = await db.Accounts.SingleAsync(a => a.Id == accountId);
            account.Credit(Brl(10m), Ref(), Now).IsSuccess.ShouldBeTrue();
            await db.SaveChangesAsync();
        }

        initial.ShouldBe(0);
        (await ReadVersionAsync(accountId)).ShouldBe(2);
    }

    [Fact]
    public async Task ConcurrentUpdates_Should_ThrowConcurrencyException_ForTheSlowerWriter()
    {
        Guid accountId = await SeedAccountAsync(balance: 100m);

        using IServiceScope first = CreateScope();
        using IServiceScope second = CreateScope();
        AccountsDbContext firstDb = Db(first);
        AccountsDbContext secondDb = Db(second);

        Account firstAccount = await firstDb.Accounts.SingleAsync(a => a.Id == accountId);
        Account secondAccount = await secondDb.Accounts.SingleAsync(a => a.Id == accountId);

        firstAccount.Credit(Brl(10m), Ref(), Now).IsSuccess.ShouldBeTrue();
        secondAccount.Credit(Brl(20m), Ref(), Now).IsSuccess.ShouldBeTrue();

        await firstDb.SaveChangesAsync();

        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => secondDb.SaveChangesAsync());
        (await ReadVersionAsync(accountId)).ShouldBe(1);
    }

    [Fact]
    public async Task ConcurrentReservations_Should_ThrowConcurrencyException_ForTheSlowerWriter()
    {
        Guid accountId = await SeedAccountAsync(balance: 100m);

        using IServiceScope first = CreateScope();
        using IServiceScope second = CreateScope();
        AccountsDbContext firstDb = Db(first);
        AccountsDbContext secondDb = Db(second);

        Account firstAccount = await firstDb.Accounts.Include(a => a.Reservations).SingleAsync(a => a.Id == accountId);
        Account secondAccount = await secondDb.Accounts.Include(a => a.Reservations).SingleAsync(a => a.Id == accountId);

        DateTime expiration = Now.AddDays(1);
        firstAccount.Reserve(Ref(), Brl(60m), expiration, Now.AddSeconds(1)).IsSuccess.ShouldBeTrue();
        secondAccount.Reserve(Ref(), Brl(60m), expiration, Now.AddSeconds(2)).IsSuccess.ShouldBeTrue();

        await firstDb.SaveChangesAsync();

        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => secondDb.SaveChangesAsync());
        (await ReadVersionAsync(accountId)).ShouldBe(1);
    }

    private async Task<long> ReadVersionAsync(Guid accountId)
    {
        using IServiceScope scope = CreateScope();

        return await Db(scope).Accounts.Where(a => a.Id == accountId).Select(a => a.Version).SingleAsync();
    }
}
