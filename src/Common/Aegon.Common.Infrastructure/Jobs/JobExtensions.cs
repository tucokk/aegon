using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Quartz;

namespace Aegon.Common.Infrastructure.Jobs;

// S3398: the analyzer does not understand that the private helpers are used from the extension block.
// S3011: reading the protected Interval/CronExpressions of the jobs by reflection is intentional.
#pragma warning disable S3398, S3011
public static class JobExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddJobs(Assembly assembly)
        {
            List<Type> types = assembly.GetTypes().Where(type => !type.IsAbstract).ToList();

            IEnumerable<Type> intervalJobs = types
                .Where(t => IsSubclassOfOpenGeneric(t, typeof(IntervalJob<>)));

            IEnumerable<Type> cronJobs = types
                .Where(t => IsSubclassOfOpenGeneric(t, typeof(CronJob<>)));

            foreach (Type job in intervalJobs)
            {
                services.AddSingleton(
                    typeof(IConfigureOptions<QuartzOptions>),
                    CreateIntervalJobConfiguration(job));
            }

            foreach (Type job in cronJobs)
            {
                services.AddSingleton(
                    typeof(IConfigureOptions<QuartzOptions>),
                    CreateCronJobConfiguration(job));
            }

            return services;
        }
    }

    private static object CreateIntervalJobConfiguration(Type type)
    {
        var interval = (TimeSpan)type
            .GetProperty("Interval", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(RuntimeHelpers.GetUninitializedObject(type))!;

        return Activator.CreateInstance(typeof(IntervalJobConfiguration<>).MakeGenericType(type), interval)!;
    }

    private static object CreateCronJobConfiguration(Type type)
    {
        var expressions = (List<string>)type
            .GetProperty("CronExpressions", BindingFlags.NonPublic | BindingFlags.Instance)!
            .GetValue(RuntimeHelpers.GetUninitializedObject(type))!;

        return Activator.CreateInstance(typeof(CronJobConfiguration<>).MakeGenericType(type), expressions)!;
    }

    private static bool IsSubclassOfOpenGeneric(Type type, Type openGenericType)
    {
        Type? current = type.BaseType;
        while (current is not null && current != typeof(object))
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == openGenericType)
            {
                return true;
            }

            current = current.BaseType;
        }

        return false;
    }
}
#pragma warning restore S3398, S3011
