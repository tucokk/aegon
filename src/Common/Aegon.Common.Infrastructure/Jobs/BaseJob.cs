using Aegon.Common.Application.Clock;
using Microsoft.Extensions.Logging;
using Quartz;

namespace Aegon.Common.Infrastructure.Jobs;

[DisallowConcurrentExecution]
public abstract class BaseJob<TJob>(ILogger<TJob> logger, IDateTimeProvider dateTimeProvider) : IJob
{
    protected IDateTimeProvider DateTimeProvider { get; } = dateTimeProvider;

    protected virtual bool EnableLogging => false;

    public async Task Execute(IJobExecutionContext context)
    {
        string jobName = typeof(TJob).Name;

        if (EnableLogging)
        {
            logger.LogInformation("{Job} - Starting execution at {UtcNow}", jobName, DateTimeProvider.UtcNow);
        }

        await Handle(context);

        if (EnableLogging)
        {
            logger.LogInformation("{Job} - Finished execution at {UtcNow}", jobName, DateTimeProvider.UtcNow);
        }
    }

    public abstract Task Handle(IJobExecutionContext context);
}
