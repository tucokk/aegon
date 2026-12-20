using System.Xml.Linq;
using Aegon.Modules.Bacen.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aegon.Modules.Bacen.IntegrationTests;

[Collection(nameof(IntegrationTestCollection))]
public abstract class BaseIntegrationTest : IAsyncLifetime
{
    protected BaseIntegrationTest(IntegrationTestWebAppFactory factory)
    {
        Factory = factory;
        HttpClient = factory.CreateClient();
        IcomClient = factory.CreateIcomClient();
    }

    protected IntegrationTestWebAppFactory Factory { get; }

    protected HttpClient HttpClient { get; }

    protected HttpClient IcomClient { get; }

    public async Task InitializeAsync()
    {
        await WithDbContextAsync(dbContext =>
            dbContext.Database.ExecuteSqlRawAsync("TRUNCATE TABLE bacen.inbound_messages, bacen.outbound_messages, bacen.outbound_streams, bacen.outbox_message_consumers, bacen.outbox_messages;"));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    protected async Task<T> WithDbContextAsync<T>(Func<BacenDbContext, Task<T>> action)
    {
        using IServiceScope scope = Factory.Services.CreateScope();
        BacenDbContext dbContext = scope.ServiceProvider.GetRequiredService<BacenDbContext>();

        return await action(dbContext);
    }

    protected static async Task<string> GetProblemTypeAsync(HttpResponseMessage response)
    {
        XDocument problem = XDocument.Parse(await response.Content.ReadAsStringAsync());
        XNamespace ns = "urn:ietf:rfc:7807";

        return problem.Root!.Element(ns + "type")!.Value;
    }
}
