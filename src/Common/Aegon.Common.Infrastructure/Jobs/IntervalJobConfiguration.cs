using Microsoft.Extensions.Options;
using Quartz;

namespace Aegon.Common.Infrastructure.Jobs;

internal sealed class IntervalJobConfiguration<TJob>(TimeSpan interval) : IConfigureOptions<QuartzOptions>
    where TJob : BaseJob<TJob>
{
    public void Configure(QuartzOptions options)
    {
        string jobName = typeof(TJob).FullName!;

        options.AddJob<TJob>(c => c.WithIdentity(jobName))
            .AddTrigger(c => c.ForJob(jobName).WithSimpleSchedule(s =>
            {
                s.WithInterval(interval).RepeatForever();
            }));
    }
}
