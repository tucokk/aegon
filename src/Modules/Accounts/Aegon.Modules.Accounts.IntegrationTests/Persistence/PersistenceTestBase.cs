using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Microsoft.Extensions.DependencyInjection;

namespace Aegon.Modules.Accounts.IntegrationTests.Persistence;

/// <summary>
/// Talks to the <see cref="AccountsDbContext"/> directly because the use cases do not exist yet.
/// Each seed builds its own customer and account number: the database is shared and has unique indexes.
/// </summary>
[Collection(nameof(IntegrationTestCollection))]
public abstract class PersistenceTestBase(IntegrationTestWebAppFactory factory)
{
    private static long _sequence = 1000;
    private static long _cpfSeed = 100_000_000;

    protected static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    protected IServiceScope CreateScope() => factory.Services.CreateScope();

    protected static AccountsDbContext Db(IServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<AccountsDbContext>();

    protected static Money Brl(decimal amount) => Money.Create(amount, Currency.Brl).Value;

    protected static ReconciliationIdentifier Ref() =>
        ReconciliationIdentifier.Create(Guid.NewGuid().ToString("N")).Value;

    protected static Customer NewCustomer() =>
        Customer.Create(
            "Maria da Silva",
            null,
            Document.Create(NextCpf()).Value,
            Address.Create("01310100", "SP", "São Paulo", "Avenida Paulista, 1000").Value,
            Now).Value;

    /// <summary>Persists a new active customer and returns its id.</summary>
    protected async Task<Guid> SeedCustomerAsync()
    {
        using IServiceScope scope = CreateScope();
        AccountsDbContext db = Db(scope);

        Customer customer = NewCustomer();
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        return customer.Id;
    }

    protected async Task<Guid> SeedAccountAsync(decimal balance = 0)
    {
        using IServiceScope scope = CreateScope();
        AccountsDbContext db = Db(scope);

        Customer customer = NewCustomer();

        Account account = Account.Open(
            customer, AccountNumber.Create(Interlocked.Increment(ref _sequence)).Value, Now).Value;

        if (balance > 0)
        {
            account.Credit(Brl(balance), Ref(), Now).IsSuccess.ShouldBeTrue();
        }

        // Account only stores CustomerId (no navigation), so the customer is added explicitly.
        db.Customers.Add(customer);
        db.Accounts.Add(account);
        await db.SaveChangesAsync();

        return account.Id;
    }

    private static string NextCpf()
    {
        string digits = Interlocked.Increment(ref _cpfSeed).ToString("D9");
        int first = CheckDigit(digits, 10);
        int second = CheckDigit(digits + first, 11);

        return $"{digits}{first}{second}";
    }

    private static int CheckDigit(string digits, int weight)
    {
        int sum = 0;
        foreach (char c in digits)
        {
            sum += (c - '0') * weight--;
        }

        int rest = sum * 10 % 11;

        return rest == 10 ? 0 : rest;
    }
}
