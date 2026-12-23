using System.Diagnostics;
using Aegon.Common.Application.Tracing;
using Aegon.Common.Domain;
using MediatR;

namespace Aegon.Common.Application.Behaviors;

internal sealed class TracingPipelineBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : class
    where TResponse : Result
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        // A request outside any trace comes from a job polling on a timer: a trace per tick would only be noise
        if (Activity.Current is null)
        {
            return await next(cancellationToken);
        }

        Type requestType = typeof(TRequest);
        string moduleName = AegonActivitySource.ModuleOf(requestType);

        using Activity? activity = AegonActivitySource.Instance.StartActivity(
            $"{moduleName} {AegonActivitySource.DisplayName(requestType)}");

        activity?.SetTag("aegon.module", moduleName);
        activity?.SetTag("aegon.request", requestType.FullName);

        try
        {
            TResponse result = await next(cancellationToken);

            if (result.IsFailure)
            {
                activity?.SetTag("aegon.error.code", result.Error.Code);
                activity?.SetTag("aegon.error.type", result.Error.Type.ToString());

                // Validation, not found and conflict are answers to the caller, not faults of the system
                if (result.Error.Type is ErrorType.Failure or ErrorType.Problem)
                {
                    activity?.SetStatus(ActivityStatusCode.Error, result.Error.Code);
                }
            }

            return result;
        }
        catch (Exception exception)
        {
            activity.RecordException(exception);
            throw;
        }
    }
}
