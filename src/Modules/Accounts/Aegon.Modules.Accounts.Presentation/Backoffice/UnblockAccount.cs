using Aegon.Common.Domain;
using Aegon.Common.Presentation.ApiResults;
using Aegon.Common.Presentation.Endpoints;
using Aegon.Modules.Accounts.Application.Accounts.UnblockAccount;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Aegon.Modules.Accounts.Presentation.Backoffice;

internal sealed class UnblockAccount : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("backoffice/accounts/{agency}/{accountNumber}/unblock", async (
            string agency,
            string accountNumber,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            Result<UnblockAccountResponse> result = await sender.Send(
                new UnblockAccountCommand(agency, accountNumber),
                cancellationToken);

            return result.Match(Results.Ok, ApiResults.Problem);
        })
            .WithSummary("Unblock an account as an operator")
            .WithTags(Tags.Backoffice);
    }
}
