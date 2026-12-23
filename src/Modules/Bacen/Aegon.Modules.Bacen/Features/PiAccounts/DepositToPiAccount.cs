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
using Microsoft.EntityFrameworkCore.Storage;

namespace Aegon.Modules.Bacen.Features.PiAccounts;

internal sealed class DepositToPiAccount
{
    internal sealed record Request(decimal Amount);

    internal sealed record Command(string Ispb, decimal Amount) : ICommand<PiAccountResponse>;

    internal sealed class Handler(BacenDbContext dbContext) : ICommandHandler<Command, PiAccountResponse>
    {
        public async Task<Result<PiAccountResponse>> Handle(Command request, CancellationToken cancellationToken)
        {
            await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            var accounts = await dbContext.LockPiAccountsAsync([Ispb.Create(request.Ispb).Value], cancellationToken);
            if (accounts.Count == 0)
            {
                return PiAccountErrors.NotFound;
            }

            var account = accounts[0];
            var result = account.Deposit(request.Amount);
            
            if (result.IsFailure)
            {
                return result.Error;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return PiAccountResponse.From(account);
        }
    }

    internal sealed class Endpoint : ISimulatorEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("api/v1/simulator/pi-accounts/{ispb:ispb}/deposits", async (
                string ispb,
                Request request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                Result<PiAccountResponse> result = await sender.Send(
                    new Command(ispb, request.Amount),
                    cancellationToken);

                return result.IsSuccess ? Results.Ok(result.Value) : ApiResults.Problem(result);
            })
            .WithSummary("Add funds to the PI account of a participant")
            .Produces<PiAccountResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);
        }
    }
}
