using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace Aegon.Modules.Bacen.Icom;

internal static class IcomHost
{
    // The PSP sends the Host without the port (Manual das Interfaces de Comunicação 1.12, section 2.1.6), while the ICOM
    // routes match the port of the Host: a request that reached the ICOM port gets it back before the routing
    public static Func<HttpContext, RequestDelegate, Task> WithPort(int icomPort) => (context, next) =>
    {
        HostString host = context.Request.Host;

        if (icomPort > 0 && context.Connection.LocalPort == icomPort && host.HasValue && host.Port is null)
        {
            context.Request.Host = new HostString(host.Host, icomPort);
        }

        return next(context);
    };

    // Errors of the routing itself (unknown path, invalid ISPB, wrong method) come without a body:
    // the ICOM answers every error in problem+xml (section 2.1.1)
    public static Task WriteProblemAsync(StatusCodeContext statusCodeContext)
    {
        HttpContext context = statusCodeContext.HttpContext;

        IResult? problem = context.Response.StatusCode switch
        {
            StatusCodes.Status404NotFound => IcomResults.Problem(IcomErrors.NotFound),
            StatusCodes.Status405MethodNotAllowed => IcomResults.Problem(IcomErrors.MethodNotAllowed),
            _ => null
        };

        return problem?.ExecuteAsync(context) ?? Task.CompletedTask;
    }
}
