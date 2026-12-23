using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Domain.PiAccounts;

namespace Aegon.Modules.Bacen.Domain.Payments;

public sealed class Payment : Entity
{
    public const int MaxTransactionsPerOrder = 10;

    public static readonly TimeSpan IdempotencyWindow = TimeSpan.FromHours(24);

    // The EndToEndId may be up to 12 hours away from the SPI clock
    public static readonly TimeSpan EndToEndIdentifierTolerance = TimeSpan.FromHours(12);

    private Payment()
    {
    }

    public Guid Id { get; private init; }
    public EndToEndIdentifier EndToEndIdentifier { get; private init; } = null!;
    public Ispb PayerIspb { get; private init; } = null!;
    public Ispb ReceiverIspb { get; private init; } = null!;
    public decimal Amount { get; private init; }
    public PaymentPriority Priority { get; private init; }
    public PaymentServiceLevel ServiceLevel { get; private init; }
    public OriginalInstruction OriginalInstruction { get; private init; } = null!;
    public PaymentStatus Status { get; private set; }
    public PaymentRejectionReason? RejectionReason { get; private set; }
    public string? RejectionDetails { get; private set; }
    public DateTime AcceptedAtUtc { get; private init; }
    public DateTime ReceivedAtUtc { get; private init; }
    public DateTime? SettledAtUtc { get; private set; }
    public DateTime? RejectedAtUtc { get; private set; }

    public static Payment Initiate(PaymentOrder order, PiAccount? payerAccount, PiAccount? receiverAccount, DateTime utcNow)
    {
        var payment = new Payment
        {
            Id = Guid.CreateVersion7(),
            EndToEndIdentifier = order.EndToEndIdentifier,
            PayerIspb = order.PayerIspb,
            ReceiverIspb = order.ReceiverIspb,
            Amount = order.Amount,
            Priority = order.Priority,
            ServiceLevel = order.ServiceLevel,
            OriginalInstruction = order.OriginalInstruction,
            Status = PaymentStatus.AwaitingReceiver,
            AcceptedAtUtc = order.AcceptedAtUtc,
            ReceivedAtUtc = utcNow
        };

        PaymentRejectionReason? reason = Check(order, payerAccount, receiverAccount, utcNow);
        if (reason is null && payerAccount!.Block(order.Amount).IsFailure)
        {
            reason = PaymentRejectionReason.InsufficientFunds;
        }

        if (reason is not null)
        {
            payment.Status = PaymentStatus.Rejected;
            payment.RejectionReason = reason;
            payment.RejectedAtUtc = utcNow;
        }

        return payment;
    }

    // An identical order gets the answer already sent; a different one with the same identifier is an error
    public RepeatedOrderOutcome Repeat(OriginalInstruction instruction, DateTime utcNow)
    {
        if (utcNow - ReceivedAtUtc > IdempotencyWindow)
        {
            return RepeatedOrderOutcome.IdentifierExpired;
        }

        if (instruction.Hash != OriginalInstruction.Hash)
        {
            return RepeatedOrderOutcome.ConflictingContent;
        }

        return Status == PaymentStatus.AwaitingReceiver
            ? RepeatedOrderOutcome.StillInProgress
            : RepeatedOrderOutcome.RepeatResponse;
    }

    public Result Settle(PiAccount payerAccount, PiAccount receiverAccount, DateTime utcNow)
    {
        if (Status != PaymentStatus.AwaitingReceiver)
        {
            return PaymentErrors.NotAwaitingReceiver;
        }

        payerAccount.Debit(Amount);
        receiverAccount.Credit(Amount);

        Status = PaymentStatus.Settled;
        SettledAtUtc = utcNow;

        return Result.Success();
    }

    public Result RejectByReceiver(
        PiAccount payerAccount,
        PaymentRejectionReason? reason,
        string? details,
        DateTime utcNow)
    {
        if (Status != PaymentStatus.AwaitingReceiver)
        {
            return PaymentErrors.NotAwaitingReceiver;
        }

        payerAccount.Release(Amount);

        Status = PaymentStatus.RejectedByReceiver;
        RejectionReason = reason;
        RejectionDetails = details;
        RejectedAtUtc = utcNow;

        return Result.Success();
    }

    // The cycle ends at the settlement: from t0' to t4 at most 40 s in the primary channel (Manual de Tempos 7.0, section 1.1)
    public bool IsOverdue(DateTime utcNow, TimeSpan settlementTimeout) =>
        Status == PaymentStatus.AwaitingReceiver && utcNow - AcceptedAtUtc > settlementTimeout;

    // The SPI rejects the order with AB03 and releases the amount blocked for it
    public Result RejectBySettlementTimeout(PiAccount payerAccount, DateTime utcNow)
    {
        if (Status != PaymentStatus.AwaitingReceiver)
        {
            return PaymentErrors.NotAwaitingReceiver;
        }

        payerAccount.Release(Amount);

        Status = PaymentStatus.Rejected;
        RejectionReason = PaymentRejectionReason.SettlementTimeout;
        RejectedAtUtc = utcNow;

        return Result.Success();
    }

    private static PaymentRejectionReason? Check(
        PaymentOrder order,
        PiAccount? payerAccount,
        PiAccount? receiverAccount,
        DateTime utcNow)
    {
        if (payerAccount is null)
        {
            return PaymentRejectionReason.UnknownPayerParticipant;
        }

        if (receiverAccount is null)
        {
            return PaymentRejectionReason.UnknownReceiverParticipant;
        }

        if (!payerAccount.IsActive || !receiverAccount.IsActive)
        {
            return PaymentRejectionReason.ParticipantNotActive;
        }

        if (order.PayerIspb != order.SenderIspb)
        {
            return PaymentRejectionReason.IncorrectSettlementAgent;
        }

        // Pix between accounts of the same participant does not go through the SPI (docs/decisions/same-ispb-routing.md)
        if (order.PayerIspb == order.ReceiverIspb)
        {
            return PaymentRejectionReason.SameParticipant;
        }

        if (order.Amount <= 0)
        {
            return PaymentRejectionReason.ZeroAmount;
        }

        if ((utcNow - order.EndToEndIdentifier.CreatedAtUtc).Duration() > EndToEndIdentifierTolerance)
        {
            return PaymentRejectionReason.InvalidEndToEndIdentifier;
        }

        // The simulator has only the primary channel: scheduled payments go through the secondary one
        if (order.ServiceLevel == PaymentServiceLevel.Scheduled)
        {
            return PaymentRejectionReason.ContentIncompatibleWithRules;
        }

        return null;
    }
}
