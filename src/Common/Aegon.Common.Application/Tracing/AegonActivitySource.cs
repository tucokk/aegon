using System.Diagnostics;

namespace Aegon.Common.Application.Tracing;

public static class AegonActivitySource
{
    public const string Name = "Aegon";

    public static ActivitySource Instance { get; } = new(Name);

    // Aegon.Modules.<Module>.(...)
    public static string ModuleOf(Type type) => type.FullName!.Split('.')[2];

    // Slices name their types Command and Handler, so a nested type keeps the name of the type that holds it
    public static string DisplayName(Type type) =>
        type.DeclaringType is null ? type.Name : $"{type.DeclaringType.Name}.{type.Name}";

    public static void RecordException(this Activity? activity, Exception exception)
    {
        activity?.AddException(exception);
        activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
    }
}
