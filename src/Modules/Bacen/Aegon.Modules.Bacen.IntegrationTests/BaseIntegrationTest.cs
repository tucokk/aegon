using System.Xml.Linq;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Infrastructure.Outbox;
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
            dbContext.Database.ExecuteSqlRawAsync("TRUNCATE TABLE bacen.inbound_messages, bacen.outbound_messages, bacen.outbound_streams, bacen.pi_accounts, bacen.payments, bacen.outbox_message_consumers, bacen.outbox_messages;"));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    protected async Task<T> WithDbContextAsync<T>(Func<BacenDbContext, Task<T>> action)
    {
        using IServiceScope scope = Factory.Services.CreateScope();
        BacenDbContext dbContext = scope.ServiceProvider.GetRequiredService<BacenDbContext>();

        return await action(dbContext);
    }

    // Quartz is off in the tests, so the job runs here instead of waiting for its interval
    protected async Task RunProcessOutboxJobAsync(IServiceProvider? services = null)
    {
        using IServiceScope scope = (services ?? Factory.Services).CreateScope();
        ProcessOutboxJob job = ActivatorUtilities.CreateInstance<ProcessOutboxJob>(scope.ServiceProvider);

        // The job does not read the Quartz context
        await job.Execute(null!);
    }

    // A message is validated by one domain event and processed by the next, so the job runs until the outbox is empty
    // services: the ones of a factory with other settings (WithWebHostBuilder), when the handlers must see them
    protected async Task RunProcessOutboxJobUntilIdleAsync(IServiceProvider? services = null)
    {
        const int maxRuns = 10;

        for (int run = 0; run < maxRuns; run++)
        {
            await RunProcessOutboxJobAsync(services);

            bool pending = await WithDbContextAsync(dbContext => dbContext.Database
                .SqlQueryRaw<int>("SELECT 1 AS \"Value\" FROM bacen.outbox_messages WHERE processed_at_utc IS NULL")
                .AnyAsync());

            if (!pending)
            {
                return;
            }
        }

        throw new InvalidOperationException("The outbox did not become idle.");
    }

    protected static Domain.Ispb Participant(string ispb) => Domain.Ispb.Create(ispb).Value;

    protected static async Task<string> GetProblemTypeAsync(HttpResponseMessage response)
    {
        XDocument problem = XDocument.Parse(await response.Content.ReadAsStringAsync());
        XNamespace ns = "urn:ietf:rfc:7807";

        return problem.Root!.Element(ns + "type")!.Value;
    }
}
