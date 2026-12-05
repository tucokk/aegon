using Microsoft.AspNetCore.Routing;

namespace Aegon.Common.Presentation.Endpoints;

public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}