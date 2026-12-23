using Aegon.Common.Application.Clock;
using Aegon.Common.Infrastructure.Jobs;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain.Streams;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quartz;

namespace Aegon.Modules.Bacen.Features.Streams;

// A stream left without DELETE is removed by the ICOM (Manual das Interfaces de Comunicação 1.12, sections 2.1.1 and 2.2.2.3).
// Reads already treat it as gone after the idle timeout: this only records it, and its unconfirmed messages come back
// through the redelivery timeout.
internal sealed class ExpireIdleStreams(
    IServiceScopeFactory serviceScopeFactory,
    IOptions<StreamOptions> options,
    IDateTimeProvider dateTimeProvider,
    ILogger<ExpireIdleStreams> logger) : IntervalJob<ExpireIdleStreams>(logger, dateTimeProvider)
{
    protected override TimeSpan Interval => TimeSpan.FromSeconds(30);

    public override async Task Handle(IJobExecutionContext context)
    {
        using IServiceScope scope = serviceScopeFactory.CreateScope();
        BacenDbContext dbContext = scope.ServiceProvider.GetRequiredService<BacenDbContext>();

        DateTime idleSince = DateTimeProvider.UtcNow - options.Value.IdleTimeout;

        // A single UPDATE: a read holding the stream row finishes first, and its new activity keeps the stream open
        await dbContext.OutboundStreams
            .Where(s => s.Status == OutboundStreamStatus.Open && s.LastActivityAtUtc < idleSince)
            .ExecuteUpdateAsync(setters => 
                setters.SetProperty(s => s.Status, OutboundStreamStatus.Expired));
    }
}
