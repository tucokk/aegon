using Aegon.Common.Application.Clock;
using Microsoft.Extensions.Logging;

namespace Aegon.Common.Infrastructure.Jobs;

public abstract class IntervalJob<TJob>(ILogger<TJob> logger, IDateTimeProvider dateTimeProvider)
    : BaseJob<TJob>(logger, dateTimeProvider)
{
    protected abstract TimeSpan Interval { get; }
}
