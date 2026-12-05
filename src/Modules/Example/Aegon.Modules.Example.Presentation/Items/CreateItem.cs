using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Aegon.Common.Domain;
using Aegon.Common.Presentation.ApiResults;
using Aegon.Common.Presentation.Endpoints;
using Aegon.Modules.Example.Application.Items.CreateItem;

namespace Aegon.Modules.Example.Presentation.Items;

internal sealed class CreateItem : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("items", async (
            CreateItemRequest request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            Result<Guid> result = await sender.Send(
                new CreateItemCommand(request.Name, request.Description),
                cancellationToken);

            return result.Match(
                id => Results.Created($"/items/{id}", id),
                ApiResults.Problem);
        })
            .WithSummary("Create an item")
            .WithTags(Tags.Items);
    }
}
