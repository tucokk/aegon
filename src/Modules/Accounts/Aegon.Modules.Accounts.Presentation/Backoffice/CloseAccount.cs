using Aegon.Common.Domain;
using Aegon.Common.Presentation.ApiResults;
using Aegon.Common.Presentation.Endpoints;
using Aegon.Modules.Accounts.Application.Accounts.CloseAccount;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Aegon.Modules.Accounts.Presentation.Backoffice;

internal sealed class CloseAccount : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("backoffice/accounts/{agency}/{accountNumber}/close", async (
            string agency,
            string accountNumber,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            Result<CloseAccountResponse> result = await sender.Send(
                new CloseAccountCommand(agency, accountNumber),
                cancellationToken);

            return result.Match(Results.Ok, ApiResults.Problem);
        })
            .WithSummary("Close an account as an operator")
            .WithTags(Tags.Backoffice);
    }
}
