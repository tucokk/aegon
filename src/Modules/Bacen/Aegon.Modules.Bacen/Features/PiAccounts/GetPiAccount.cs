using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Common.Presentation.ApiResults;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.PiAccounts;
using Aegon.Modules.Bacen.Simulator;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Bacen.Features.PiAccounts;

internal sealed class GetPiAccount
{
    internal sealed record Query(string Ispb) : IQuery<PiAccountResponse>;

    internal sealed class Handler(BacenDbContext dbContext) : IQueryHandler<Query, PiAccountResponse>
    {
        public async Task<Result<PiAccountResponse>> Handle(Query request, CancellationToken cancellationToken)
        {
            PiAccount? account = await dbContext.PiAccounts
                .AsNoTracking()
                .SingleOrDefaultAsync(a => a.Ispb == Ispb.Create(request.Ispb).Value, cancellationToken);

            return account is null ? PiAccountErrors.NotFound : PiAccountResponse.From(account);
        }
    }

    internal sealed class Endpoint : ISimulatorEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("api/v1/simulator/pi-accounts/{ispb:ispb}", async (
                string ispb,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                Result<PiAccountResponse> result = await sender.Send(new Query(ispb), cancellationToken);

                return result.IsSuccess ? Results.Ok(result.Value) : ApiResults.Problem(result);
            })
            .WithSummary("PI account of a participant")
            .Produces<PiAccountResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        }
    }
}
