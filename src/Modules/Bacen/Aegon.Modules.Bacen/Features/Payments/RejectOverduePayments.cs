using System.Diagnostics;
using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Application.Tracing;
using Aegon.Common.Domain;
using Aegon.Common.Infrastructure.Jobs;
using Aegon.Modules.Bacen.Application.Abstractions.Messages;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Domain.PiAccounts;
using Aegon.Modules.Bacen.Features.Failures;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quartz;

namespace Aegon.Modules.Bacen.Features.Payments;

// The rejection after the timeout is always made by the SPI and told to the participants (Manual de Tempos 7.0, section 1.1).
// The acervo does not say who gets it nor what happens to the blocked amount: both participants get the pacs.002 RJCT AB03
// and the amount goes back to the payer (docs/decisions/bacen-simulation.md).
internal sealed class RejectOverduePayments
{
    private const int BatchSize = 50;

    internal sealed record Command : ICommand;

    internal sealed class Handler(
        BacenDbContext dbContext,
        IParticipantNotifier notifier,
        IDateTimeProvider dateTimeProvider,
        IOptions<FailureOptions> options,
        ILogger<Handler> logger) : ICommandHandler<Command>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
        {
            if (!options.Value.IsSettlementTimeoutEnabled)
            {
                return Result.Success();
            }

            DateTime overdueSince = dateTimeProvider.UtcNow - options.Value.SettlementTimeout;

            var overdue = await dbContext.Payments
                .AsNoTracking()
                .Where(p => p.Status == PaymentStatus.AwaitingReceiver && p.AcceptedAtUtc < overdueSince)
                .OrderBy(p => p.AcceptedAtUtc)
                .Select(p => new { p.Id, p.PayerIspb, p.ReceiverIspb })
                .Take(BatchSize)
                .ToListAsync(cancellationToken);

            foreach (var payment in overdue)
            {
                await RejectAsync(payment.Id, payment.PayerIspb, payment.ReceiverIspb, cancellationToken);
                dbContext.ChangeTracker.Clear();
            }

            return Result.Success();
        }

        private async Task RejectAsync(Guid paymentId, Ispb payerIspb, Ispb receiverIspb, CancellationToken cancellationToken)
        {
            // The job runs outside any trace: each rejection starts its own, which the AB03 messages carry on
            using Activity? activity = AegonActivitySource.Instance.StartActivity("Bacen RejectOverduePayments.Payment");
            activity?.SetTag("aegon.module", "Bacen");
            activity?.SetTag("aegon.payment.id", paymentId);

            await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            // The answer of the receiver takes the same locks: the payment is read only once they are held
            Dictionary<Ispb, PiAccount> accounts = (await dbContext.LockPiAccountsAsync(
                    [payerIspb, receiverIspb],
                    cancellationToken))
                .ToDictionary(a => a.Ispb);

            Payment payment = await dbContext.Payments.SingleAsync(p => p.Id == paymentId, cancellationToken);

            DateTime utcNow = dateTimeProvider.UtcNow;
            if (!payment.IsOverdue(utcNow, options.Value.SettlementTimeout) ||
                payment.RejectBySettlementTimeout(accounts[payerIspb], utcNow).IsFailure)
            {
                return;
            }

            notifier.InformPayerOfOutcome(payment);
            notifier.InformReceiverOfOutcome(payment);

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            activity?.SetTag("pix.end_to_end_id", payment.EndToEndIdentifier.Value);

            logger.LogInformation(
                "Payment rejected by the settlement timeout [endToEndId: {EndToEndId}, payer: {Payer}, receiver: {Receiver}]",
                payment.EndToEndIdentifier.Value,
                payerIspb.Value,
                receiverIspb.Value);
        }
    }

    internal sealed class RejectOverduePaymentsJob(
        IServiceScopeFactory serviceScopeFactory,
        IDateTimeProvider dateTimeProvider,
        ILogger<RejectOverduePaymentsJob> logger) : IntervalJob<RejectOverduePaymentsJob>(logger, dateTimeProvider)
    {
        protected override TimeSpan Interval => TimeSpan.FromSeconds(1);

        public override async Task Handle(IJobExecutionContext context)
        {
            using IServiceScope scope = serviceScopeFactory.CreateScope();

            await scope.ServiceProvider.GetRequiredService<ISender>().Send(new Command());
        }
    }
}
