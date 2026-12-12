using Aegon.Common.Domain;
using Aegon.Common.Presentation.ApiResults;
using Aegon.Common.Presentation.Endpoints;
using Aegon.Modules.Accounts.Application.Accounts.OpenAccount;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Aegon.Modules.Accounts.Presentation.Accounts;

internal sealed class OpenAccount : IEndpoint
{
    internal sealed record OpenAccountRequest(string Document, string Name, string? TradeName);
    
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("accounts", async (
            OpenAccountRequest request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            Result<OpenAccountResponse> result = await sender.Send(
                new OpenAccountCommand(request.Document, request.Name, request.TradeName),
                cancellationToken);

            return result.Match(
                response => Results.Json(response, statusCode: StatusCodes.Status201Created),
                ApiResults.Problem);
        })
            .WithSummary("Open an account")
            .WithTags(Tags.Accounts);
    }
}