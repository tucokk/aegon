using System.Text;
using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Xml;
using Microsoft.AspNetCore.Http;

namespace Aegon.Modules.Bacen.Icom;

// RFC 7807 in XML, as in the Manual das Interfaces de Comunicação 1.12, section 2.1.1
internal static class IcomResults
{
#pragma warning disable S1075 // Fixed by the Manual das Interfaces de Comunicação, not a path of the environment
    private const string TypeBaseUri = "https://icom.pi.rsfn.net.br/api/v1/error/";
#pragma warning restore S1075

    private static readonly Dictionary<string, int> StatusCodes = new()
    {
        [IcomErrors.LengthRequired.Code] = Microsoft.AspNetCore.Http.StatusCodes.Status411LengthRequired,
        [IcomErrors.PayloadTooLarge.Code] = Microsoft.AspNetCore.Http.StatusCodes.Status413PayloadTooLarge,
        [IcomErrors.UnsupportedMediaType.Code] = Microsoft.AspNetCore.Http.StatusCodes.Status415UnsupportedMediaType,
        [IcomErrors.NotAcceptable.Code] = Microsoft.AspNetCore.Http.StatusCodes.Status406NotAcceptable,
        [IcomErrors.NotFound.Code] = Microsoft.AspNetCore.Http.StatusCodes.Status404NotFound,
        [IcomErrors.Gone.Code] = Microsoft.AspNetCore.Http.StatusCodes.Status410Gone,
        [IcomErrors.TooManyStreams.Code] = Microsoft.AspNetCore.Http.StatusCodes.Status429TooManyRequests,
        [IcomErrors.MethodNotAllowed.Code] = Microsoft.AspNetCore.Http.StatusCodes.Status405MethodNotAllowed,
        [IcomErrors.ServiceUnavailable.Code] = Microsoft.AspNetCore.Http.StatusCodes.Status503ServiceUnavailable,
        [IcomErrors.InternalServerError.Code] = Microsoft.AspNetCore.Http.StatusCodes.Status500InternalServerError
    };

    public static IResult Problem(Error error)
    {
        // Command validation errors (ValidationError) are a bad request for the ICOM
        Error problem = error is ValidationError ? IcomErrors.BadRequest : error;

        string content = XmlDocumentBuilder
            .Create("problem", "urn:ietf:rfc:7807")
            .Element("type", TypeBaseUri + problem.Code)
            .Element("title", problem.Description)
            .ToString();

        return Results.Text(
            content,
            IcomContentTypes.ProblemXml,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            statusCode: StatusCodes.GetValueOrDefault(problem.Code, Microsoft.AspNetCore.Http.StatusCodes.Status400BadRequest));
    }
}
