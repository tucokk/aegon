using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.OpenApi;

namespace Aegon.Modules.Bacen.Icom;

internal static class IcomOpenApi
{
    // Documentation only: Accepts() would make routing answer 415 before the ICOM rules run
    public static RouteHandlerBuilder AcceptsIcomMessages(this RouteHandlerBuilder builder) =>
        builder.AddOpenApiOperationTransformer((operation, _, _) =>
        {
            operation.RequestBody = new OpenApiRequestBody
            {
                Required = true,
                Content = new Dictionary<string, OpenApiMediaType>
                {
                    [IcomContentTypes.Xml] = new() { Schema = new OpenApiSchema { Type = JsonSchemaType.String } },
                    [IcomContentTypes.MultipartMixed] = new() { Schema = new OpenApiSchema { Type = JsonSchemaType.String } }
                }
            };

            return Task.CompletedTask;
        });

    public static RouteHandlerBuilder ProducesIcomProblems(this RouteHandlerBuilder builder, params int[] statusCodes)
    {
        foreach (int statusCode in statusCodes)
        {
            builder.Produces(statusCode, contentType: IcomContentTypes.ProblemXml);
        }

        return builder;
    }
}
