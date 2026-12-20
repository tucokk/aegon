using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using Aegon.Modules.Bacen.Xml;
using Aegon.Modules.Bacen.Icom;

namespace Aegon.Modules.Bacen.Features.Catalog;

// Manual das Interfaces de Comunicação 1.12, section 2.2.3
internal sealed class GetCatalog : IIcomEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("api/v1/in/catalog", (IOptions<CatalogOptions> options) => ToXml(options.Value.In))
            .WithSummary("Message versions accepted on input")
            .Produces(StatusCodes.Status200OK, contentType: IcomContentTypes.Xml);

        app.MapGet("api/v1/out/catalog", (IOptions<CatalogOptions> options) => ToXml(options.Value.Out))
            .WithSummary("Message versions sent on output")
            .Produces(StatusCodes.Status200OK, contentType: IcomContentTypes.Xml);
    }

    private static IResult ToXml(IEnumerable<string> messages) =>
        Results.Bytes(
            XmlDocumentBuilder.Create("Catalog").Elements("Message", messages).ToBytes(),
            IcomContentTypes.Xml);
}
