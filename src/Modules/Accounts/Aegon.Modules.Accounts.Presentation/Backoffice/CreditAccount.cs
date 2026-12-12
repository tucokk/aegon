using Aegon.Common.Domain;
using Aegon.Common.Presentation.ApiResults;
using Aegon.Common.Presentation.Endpoints;
using Aegon.Modules.Accounts.Application.Accounts.CreditAccount;
using Aegon.Modules.Accounts.Domain.Accounts;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Aegon.Modules.Accounts.Presentation.Backoffice;

internal sealed class CreditAccount : IEndpoint
{
    internal sealed record CreditAccountRequest(string Identifier, decimal Amount);
    
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("backoffice/accounts/{agency}/{accountNumber}/credits", async (
            string agency,
            string accountNumber,
            CreditAccountRequest request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            Result<CreditAccountResponse> result = await sender.Send(
                new CreditAccountCommand(agency, accountNumber, request.Identifier, request.Amount),
                cancellationToken);

            return result.Match(
                response => Results.Json(response, statusCode: StatusCodes.Status201Created),
                ApiResults.Problem);
        })
            .WithSummary("Credit an account as an operator")
            .WithTags(Tags.Backoffice);
    }
}