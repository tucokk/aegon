using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Common.Presentation.ApiResults;
using Aegon.Modules.Bacen.Application.Abstractions;
using Aegon.Modules.Bacen.Application.Abstractions.SimulatedPsp;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Simulator;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.Features.SimulatedPsp;

// The simulated PSP sends a Pix: the pacs.008 goes through the same path as one posted to the ICOM
internal sealed class InitiatePayment
{
    internal sealed record Request(decimal Amount, ReceiverRequest Receiver, string? Description);

    internal sealed record ReceiverRequest(
        string Ispb,
        string Document,
        string? Agency,
        string Account,
        AccountType AccountType);

    internal sealed record Response(string EndToEndIdentifier, string ResourceId);

    internal sealed record Command(
        string? ReceiverIspb,
        decimal Amount,
        string? Document,
        string? Agency,
        string? Account,
        AccountType AccountType,
        string? Description) : ICommand<Response>;

    internal sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(c => c.ReceiverIspb)
                .Must(Ispb.IsValid)
                .WithError(IspbErrors.InvalidFormat);

            RuleFor(c => c.Amount)
                .Must(a => a > 0 && decimal.Round(a, 2) == a)
                .WithError(SimulatedPspErrors.AmountMustBePositive);

            RuleFor(c => c.Document)
                .Must(UserAccountFormats.IsDocument)
                .WithError(SimulatedPspErrors.InvalidDocument);

            RuleFor(c => c.Account)
                .Must(UserAccountFormats.IsAccount)
                .WithError(SimulatedPspErrors.InvalidAccount);

            RuleFor(c => c.Agency)
                .Must(UserAccountFormats.IsAgency)
                .WithError(SimulatedPspErrors.InvalidAgency);

            RuleFor(c => c.AccountType)
                .Must(t => Enum.IsDefined(t) && t != AccountType.Salary)
                .WithError(SimulatedPspErrors.InvalidReceiverAccountType);

            RuleFor(c => c.Description)
                .Must(d => d is null || d.Length is > 0 and <= UserAccountFormats.MaxDescriptionLength)
                .WithError(SimulatedPspErrors.DescriptionTooLong);
        }
    }

    internal sealed class Handler(
        BacenDbContext dbContext,
        ISimulatedPspMessages messages,
        IOptions<SimulatedPspOptions> options,
        IDateTimeProvider dateTimeProvider,
        ILogger<Handler> logger) : ICommandHandler<Command, Response>
    {
        public async Task<Result<Response>> Handle(Command request, CancellationToken cancellationToken)
        {
            DateTime utcNow = dateTimeProvider.UtcNow;
            
            Ispb pspIspb = Ispb.Create(options.Value.Ispb).Value;
            PayerOptions payer = options.Value.Payer;

            var transfer = new OutgoingTransfer(
                EndToEndIdentifier.New(pspIspb, utcNow),
                Ispb.Create(request.ReceiverIspb).Value,
                request.Amount,
                new UserAccount(payer.Document, payer.Agency, payer.Account, payer.AccountType, payer.Name),
                new UserAccount(request.Document!, request.Agency, request.Account!, request.AccountType),
                request.Description);

            var message = InboundMessage.Receive(
                pspIspb, 
                messages.WriteTransfer(pspIspb, transfer, utcNow), 
                utcNow);

            dbContext.InboundMessages.Add(message);
            await dbContext.SaveChangesAsync(cancellationToken);

            logger.LogInformation(
                "Simulated PSP sent a payment order [endToEndId: {EndToEndId}, receiver: {Receiver}, amount: {Amount}]",
                transfer.EndToEndIdentifier.Value,
                transfer.ReceiverIspb,
                transfer.Amount);

            return new Response(transfer.EndToEndIdentifier.Value, message.ResourceId.Value);
        }
    }

    internal sealed class Endpoint : ISimulatorEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("api/v1/simulator/psp/payments", async (
                Request request,
                ISender sender,
                CancellationToken cancellationToken) =>
            {
                Result<Response> result = await sender.Send(
                    new Command(
                        request.Receiver?.Ispb,
                        request.Amount,
                        request.Receiver?.Document,
                        request.Receiver?.Agency,
                        request.Receiver?.Account,
                        request.Receiver?.AccountType ?? AccountType.Checking,
                        request.Description),
                    cancellationToken);

                return result.IsSuccess ? Results.Accepted(value: result.Value) : ApiResults.Problem(result);
            })
            .WithSummary("Send a Pix from the simulated PSP")
            .Produces<Response>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest);
        }
    }
}
