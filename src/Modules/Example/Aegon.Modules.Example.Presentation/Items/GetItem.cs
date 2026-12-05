using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Aegon.Common.Domain;
using Aegon.Common.Presentation.ApiResults;
using Aegon.Common.Presentation.Endpoints;
using Aegon.Modules.Example.Application.Items.GetItem;

namespace Aegon.Modules.Example.Presentation.Items;

internal sealed class GetItem : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("items/{id:guid}", async (
            [FromRoute] Guid id,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            Result<ItemResponse> result = await sender.Send(new GetItemQuery(id), cancellationToken);

            return result.Match(
                response => Results.Ok(response),
                ApiResults.Problem);
        })
            .WithSummary("Get an item")
            .WithTags(Tags.Items);
    }
}
