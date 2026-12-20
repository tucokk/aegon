using Microsoft.AspNetCore.Routing;

namespace Aegon.Modules.Bacen.Icom;

internal interface IIcomEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}
