using Microsoft.AspNetCore.Routing;

namespace Aegon.Modules.Bacen.Simulator;

// Control routes of the simulator itself, outside the ICOM contract
internal interface ISimulatorEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app);
}
