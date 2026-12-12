using Aegon.Common.Domain;
using Aegon.Common.Presentation.ApiResults;
using Aegon.Common.Presentation.Endpoints;
using Aegon.Modules.Accounts.Application.Accounts.GetAccount;
using Aegon.Modules.Accounts.Domain.Accounts;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Aegon.Modules.Accounts.Presentation.Accounts;

internal sealed class GetAccount : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("accounts/{agency}/{accountNumber}", async (
                string agency,
                string accountNumber,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                Result<GetAccountResponse> result = await sender.Send(
                    new GetAccountQuery(agency, accountNumber),
                    cancellationToken);

                return result.Match(response => Results.Ok(response), ApiResults.Problem);
            })
            .WithSummary("Get an account with its balance and available balance")
            .WithTags(Tags.Accounts);
    }
}