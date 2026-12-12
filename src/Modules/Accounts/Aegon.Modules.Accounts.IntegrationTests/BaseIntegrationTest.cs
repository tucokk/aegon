using System.Text.Json;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aegon.Modules.Accounts.IntegrationTests;

[Collection(nameof(IntegrationTestCollection))]
public abstract class BaseIntegrationTest : IAsyncLifetime
{
    private readonly IntegrationTestWebAppFactory _factory;

    protected BaseIntegrationTest(IntegrationTestWebAppFactory factory)
    {
        _factory = factory;
        HttpClient = factory.CreateClient();
    }

    protected HttpClient HttpClient { get; }

    /// <summary>
    /// The container is shared by every test of the collection, so each test starts from an empty database and
    /// from the first account number (the stories expect 00000001-9, then 00000002-7).
    /// </summary>
    public async Task InitializeAsync()
    {
        await WithDbContextAsync(async dbContext =>
        {
            await dbContext.Database.ExecuteSqlRawAsync(
                "TRUNCATE TABLE accounts.movements, accounts.accounts, accounts.customers;");
            
            await dbContext.Database.ExecuteSqlRawAsync(
                "ALTER SEQUENCE accounts.account_number_seq RESTART WITH 1;");
        });
    }

    public Task DisposeAsync() => Task.CompletedTask;

    protected async Task<T> WithDbContextAsync<T>(Func<AccountsDbContext, Task<T>> action)
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        AccountsDbContext dbContext = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();

        return await action(dbContext);
    }

    protected async Task WithDbContextAsync(Func<AccountsDbContext, Task> action)
    {
        await WithDbContextAsync(async dbContext =>
        {
            await action(dbContext);
            return true;
        });
    }

    protected static async Task<string?> GetTitleAsync(HttpResponseMessage response)
    {
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        return problem.GetProperty("title").GetString();
    }

    protected static async Task<string[]> GetErrorCodesAsync(HttpResponseMessage response)
    {
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        return problem.GetProperty("errors")
            .EnumerateArray()
            .Select(error => error.GetProperty("code").GetString()!)
            .ToArray();
    }
}
