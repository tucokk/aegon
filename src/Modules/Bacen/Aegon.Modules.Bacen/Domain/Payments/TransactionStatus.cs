namespace Aegon.Modules.Bacen.Domain.Payments;

public enum TransactionStatus
{
    AcceptedByReceiver,
    Rejected,
    SettledForReceiver,
    SettledForPayer
}
