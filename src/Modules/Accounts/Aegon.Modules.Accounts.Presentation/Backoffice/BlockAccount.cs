using Aegon.Common.Domain;
using Aegon.Common.Presentation.ApiResults;
using Aegon.Common.Presentation.Endpoints;
using Aegon.Modules.Accounts.Application.Accounts.BlockAccount;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Aegon.Modules.Accounts.Presentation.Backoffice;

internal sealed class BlockAccount : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("backoffice/accounts/{agency}/{accountNumber}/block", async (
            string agency,
            string accountNumber,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            Result<BlockAccountResponse> result = await sender.Send(
                new BlockAccountCommand(agency, accountNumber),
                cancellationToken);

            return result.Match(Results.Ok, ApiResults.Problem);
        })
            .WithSummary("Block an account as an operator")
            .WithTags(Tags.Backoffice);
    }
}
