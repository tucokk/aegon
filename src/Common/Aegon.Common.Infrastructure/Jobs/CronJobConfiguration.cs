using Microsoft.Extensions.Options;
using Quartz;

namespace Aegon.Common.Infrastructure.Jobs;

internal sealed class CronJobConfiguration<TJob>(List<string> cronExpressions) : IConfigureOptions<QuartzOptions>
    where TJob : BaseJob<TJob>
{
    public void Configure(QuartzOptions options)
    {
        string jobName = typeof(TJob).FullName!;

        options.AddJob<TJob>(c => c.WithIdentity(jobName).StoreDurably());

        foreach (string expression in cronExpressions)
        {
            options.AddTrigger(c => c.ForJob(jobName).WithCronSchedule(expression));
        }
    }
}
