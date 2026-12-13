using Aegon.Common.Domain;
using Aegon.Common.Presentation.ApiResults;
using Aegon.Common.Presentation.Endpoints;
using Aegon.Modules.Accounts.Application.Accounts.GetAccountMovements;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Aegon.Modules.Accounts.Presentation.Accounts;

internal sealed class GetAccountMovements : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("accounts/{agency}/{accountNumber}/movements", async (
            string agency,
            string accountNumber,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            Result<GetAccountMovementsResponse> result = await sender.Send(
                new GetAccountMovementsQuery(agency, accountNumber),
                cancellationToken);

            return result.Match(Results.Ok, ApiResults.Problem);
        })
            .WithSummary("List the account movements of the last 30 days")
            .WithTags(Tags.Accounts);
    }
}