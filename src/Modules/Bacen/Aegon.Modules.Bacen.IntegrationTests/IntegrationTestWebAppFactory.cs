using System.Globalization;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Features.PiAccounts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Quartz;
using Testcontainers.PostgreSql;

namespace Aegon.Modules.Bacen.IntegrationTests;

public sealed class IntegrationTestWebAppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const int IcomPort = 5142;
    public const int MaxRequestBodySizeInBytes = 64 * 1024;
    public const int StreamWaitInMilliseconds = 1000;
    public const string SimulatedPspIspb = "99999040";

    private readonly PostgreSqlContainer _dbContainer = new PostgreSqlBuilder("postgres:17")
        .WithDatabase("aegon")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Database", _dbContainer.GetConnectionString());
        // No OTLP export: the tests listen to the spans themselves
        builder.UseSetting("OpenTelemetry:Endpoint", "");
        builder.UseSetting("Bacen:Icom:Port", IcomPort.ToString(CultureInfo.InvariantCulture));

        // modules.bacen.json is loaded after UseSetting, so the test values must come last
        builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Bacen:Icom:MaxRequestBodySizeInBytes"] = MaxRequestBodySizeInBytes.ToString(CultureInfo.InvariantCulture),
                ["Bacen:Icom:Stream:WaitTimeoutInMilliseconds"] = StreamWaitInMilliseconds.ToString(CultureInfo.InvariantCulture),
                ["Bacen:Icom:Stream:PollIntervalInMilliseconds"] = "50",
                // The payment cycle tests answer as 99999020 by hand
                ["Bacen:SimulatedPsp:Ispb"] = SimulatedPspIspb,
                // The simulated failures are on by default: each failure test turns its own on
                ["Bacen:Failures:LatencyInMilliseconds"] = "0",
                ["Bacen:Failures:UnavailableRate"] = "0",
                ["Bacen:Failures:TokenBucket:Enabled"] = "false",
                ["Bacen:Failures:RedeliveryRate"] = "0",
                ["Bacen:Failures:SettlementTimeoutInSeconds"] = "0"
            }));

        builder.ConfigureTestServices(services =>
        {
            foreach (ServiceDescriptor hostedService in services
                         .Where(d => d.ServiceType == typeof(IHostedService)
                                     && d.ImplementationType == typeof(QuartzHostedService)
                                     || d.ImplementationType == typeof(OpenConfiguredPiAccounts))
                         .ToList())
            {
                services.Remove(hostedService);
            }
        });
    }

    public HttpClient CreateIcomClient() =>
        CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri($"http://localhost:{IcomPort}") });

    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();

        using IServiceScope scope = Services.CreateScope();
        BacenDbContext dbContext = scope.ServiceProvider.GetRequiredService<BacenDbContext>();
        await dbContext.Database.MigrateAsync();
    }

    public new async Task DisposeAsync()
    {
        await _dbContainer.DisposeAsync();
        await base.DisposeAsync();
    }
}
