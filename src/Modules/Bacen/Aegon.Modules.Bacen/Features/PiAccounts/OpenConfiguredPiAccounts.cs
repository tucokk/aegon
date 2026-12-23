using Aegon.Common.Application.Clock;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.PiAccounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.Features.PiAccounts;

internal sealed class OpenConfiguredPiAccounts(
    IServiceScopeFactory serviceScopeFactory,
    IOptions<PiAccountOptions> options,
    IDateTimeProvider dateTimeProvider,
    ILogger<OpenConfiguredPiAccounts> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using IServiceScope scope = serviceScopeFactory.CreateScope();
        BacenDbContext dbContext = scope.ServiceProvider.GetRequiredService<BacenDbContext>();

        HashSet<Ispb> existing =
        [
            .. await dbContext.PiAccounts
                .Select(a => a.Ispb)
                .ToListAsync(cancellationToken)
        ];
        

        PiAccount[] accounts =
        [
            .. options.Value.Participants
                .Select(p =>
                    (Ispb: Ispb.Create(p.Ispb).Value, Participant: p))
                .Where(p =>
                    !existing.Contains(p.Ispb))
                .Select(p =>
                    PiAccount.Open(p.Ispb, p.Participant.InitialBalance, p.Participant.Active, dateTimeProvider.UtcNow))
        ];

        dbContext.PiAccounts.AddRange(accounts);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("PI accounts opened [ispbs: {Ispbs}]", accounts.Select(a => a.Ispb.Value));
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
