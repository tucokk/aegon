using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Aegon.Modules.Bacen.Icom;

// The ICOM answers errors in problem+xml (Manual das Interfaces de Comunicação 1.12, section 2.1.1),
// so unhandled exceptions must not reach the API's JSON exception handler
internal sealed class IcomExceptionFilter(ILogger<IcomExceptionFilter> logger) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (Exception exception) when (!context.HttpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogError(exception, "Unhandled exception on the ICOM [path: {Path}]", context.HttpContext.Request.Path);

            return IcomResults.Problem(IcomErrors.InternalServerError);
        }
    }
}
