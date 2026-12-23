namespace Aegon.Modules.Bacen.Domain.Payments;

// Reasons whose author is the receiver participant (PACS002.xlsx, domain of StsRsnInf/Rsn/Cd), for an ordinary pacs.008
public static class ReceiverRejectionReasons
{
    public static readonly IReadOnlySet<PaymentRejectionReason> All = new HashSet<PaymentRejectionReason>
    {
        PaymentRejectionReason.InvalidReceiverAccount,
        PaymentRejectionReason.BlockedReceiverAccount,
        PaymentRejectionReason.ClosedReceiverAccount,
        PaymentRejectionReason.InvalidReceiverAccountType,
        PaymentRejectionReason.TransactionForbidden,
        PaymentRejectionReason.TransactionNotSupported,
        PaymentRejectionReason.AmountAboveAccountLimit,
        PaymentRejectionReason.ReceiverDocumentInconsistentWithAccount,
        PaymentRejectionReason.IncorrectReceiverDocument,
        PaymentRejectionReason.RejectedByReceiverParticipant,
        PaymentRejectionReason.SuspectedFraud,
        PaymentRejectionReason.SanctionedPayer,
        PaymentRejectionReason.ReceiverParticipantError,
        PaymentRejectionReason.ProcessingError
    };
}
