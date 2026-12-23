using System.Diagnostics;
using Aegon.Common.Application.Tracing;

namespace Aegon.Common.Infrastructure.Tracing;

public static class MessageTracing
{
    public static string? CurrentTraceContext() =>
        Activity.Current is { IdFormat: ActivityIdFormat.W3C } activity ? activity.Id : null;

    // Without a stored context (a message from before the tracing, or raised outside a trace), it starts a new trace
    public static Activity? StartProcessing(string moduleName, string queue, string messageType, Guid messageId, string? traceContext)
    {
        ActivityContext.TryParse(traceContext, null, isRemote: true, out ActivityContext parentContext);

        Activity? activity = AegonActivitySource.Instance.StartActivity(
            $"{moduleName} {queue} {messageType}",
            ActivityKind.Consumer,
            parentContext);

        activity?.SetTag("aegon.module", moduleName);
        activity?.SetTag("messaging.system", queue);
        activity?.SetTag("messaging.message.id", messageId);

        return activity;
    }

    public static async Task TraceHandlerAsync(Type handlerType, Func<Task> handle)
    {
        using Activity? activity = AegonActivitySource.Instance.StartActivity(
            $"{AegonActivitySource.ModuleOf(handlerType)} {AegonActivitySource.DisplayName(handlerType)}");

        try
        {
            await handle();
        }
        catch (Exception exception)
        {
            activity.RecordException(exception);
            throw;
        }
    }
}
