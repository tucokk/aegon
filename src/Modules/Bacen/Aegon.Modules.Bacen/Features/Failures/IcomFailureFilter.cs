using Aegon.Modules.Bacen.Icom;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.Features.Failures;

// Latency and unavailability of the ICOM (Manual das Interfaces de Comunicação 1.12, section 2.1.1): a 503 is answered
// before the endpoint runs, so nothing is recorded (section 2.2.1.2). Only the ICOM routes, never the simulator's.
internal sealed class IcomFailureFilter(IOptions<FailureOptions> options) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        FailureOptions failures = options.Value;

        if (failures.LatencyInMilliseconds > 0)
        {
            await Task.Delay(failures.Latency, context.HttpContext.RequestAborted);
        }

        if (failures.UnavailableRate > 0 && Random.Shared.NextDouble() < failures.UnavailableRate)
        {
            return IcomResults.Problem(IcomErrors.ServiceUnavailable);
        }

        return await next(context);
    }
}
