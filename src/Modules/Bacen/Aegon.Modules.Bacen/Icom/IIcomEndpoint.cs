using Microsoft.AspNetCore.Routing;

namespace Aegon.Modules.Bacen.Icom;

internal interface IIcomEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app);
}
