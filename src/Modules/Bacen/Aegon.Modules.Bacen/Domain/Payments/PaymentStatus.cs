namespace Aegon.Modules.Bacen.Domain.Payments;

public enum PaymentStatus
{
    AwaitingReceiver,
    Settled,
    Rejected,
    RejectedByReceiver
}
