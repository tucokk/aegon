using Aegon.Modules.Bacen.Domain.Payments;

namespace Aegon.Modules.Bacen.Infrastructure.Iso20022;

internal static class PaymentCodes
{
    public static string Code(PaymentRejectionReason reason) => 
        ReasonCodes[reason];
    
    public static string Code(TransactionStatus status) => 
        StatusCodes[status];
    
    public static string Code(PaymentPriority priority) => 
        PriorityCodes[priority];
    
    public static string Code(PaymentServiceLevel serviceLevel) => 
        ServiceLevelCodes[serviceLevel];

    public static string Code(AccountType accountType) =>
        AccountTypeCodes[accountType];

    // The XSD restricts every code to these tables, so a validated message always maps
    public static PaymentRejectionReason Reason(string code) => 
        Reasons[code];
    
    public static TransactionStatus Status(string code) => 
        Statuses[code];
    
    public static PaymentPriority Priority(string code) => 
        Priorities[code];
    
    public static PaymentServiceLevel ServiceLevel(string code) => 
        ServiceLevels[code];

    private static readonly Dictionary<PaymentRejectionReason, string> ReasonCodes = new()
    {
        [PaymentRejectionReason.SettlementTimeout] = "AB03",
        [PaymentRejectionReason.ReceiverParticipantError] = "AB09",
        [PaymentRejectionReason.PayerParticipantTimeout] = "AB11",
        [PaymentRejectionReason.InvalidReceiverAccount] = "AC03",
        [PaymentRejectionReason.BlockedReceiverAccount] = "AC06",
        [PaymentRejectionReason.ClosedReceiverAccount] = "AC07",
        [PaymentRejectionReason.InvalidReceiverAccountType] = "AC14",
        [PaymentRejectionReason.TransactionForbidden] = "AG01",
        [PaymentRejectionReason.TransactionNotSupported] = "AG03",
        [PaymentRejectionReason.SameParticipant] = "AG12",
        [PaymentRejectionReason.ReturnOfReturnNotAllowed] = "AG13",
        [PaymentRejectionReason.IncorrectSettlementAgent] = "AGNT",
        [PaymentRejectionReason.ZeroAmount] = "AM01",
        [PaymentRejectionReason.AmountAboveAccountLimit] = "AM02",
        [PaymentRejectionReason.InsufficientFunds] = "AM04",
        [PaymentRejectionReason.ReturnAmountAbovePayment] = "AM09",
        [PaymentRejectionReason.InvalidAmountBreakdown] = "AM12",
        [PaymentRejectionReason.InvalidNumberOfTransactions] = "AM18",
        [PaymentRejectionReason.TaxesAboveAmount] = "AM23",
        [PaymentRejectionReason.ReceiverDocumentInconsistentWithAccount] = "BE01",
        [PaymentRejectionReason.UnregisteredPaymentInitiator] = "BE05",
        [PaymentRejectionReason.InvalidReceiverReconciliationId] = "BE15",
        [PaymentRejectionReason.QrCodeRejected] = "BE17",
        [PaymentRejectionReason.IncorrectReceiverDocument] = "CH11",
        [PaymentRejectionReason.ContentIncompatibleWithRules] = "CH16",
        [PaymentRejectionReason.RecurringPaymentCancelled] = "CN01",
        [PaymentRejectionReason.BlockedByParticipantSettings] = "DS02",
        [PaymentRejectionReason.RejectedByReceiverParticipant] = "DS04",
        [PaymentRejectionReason.SignerNotAuthorized] = "DS0G",
        [PaymentRejectionReason.ParticipantNotActive] = "DS27",
        [PaymentRejectionReason.InvalidCreationDate] = "DT02",
        [PaymentRejectionReason.ReturnDeadlineExceeded] = "DT05",
        [PaymentRejectionReason.AlreadyPaid] = "DU03",
        [PaymentRejectionReason.DuplicatePayment] = "DUPL",
        [PaymentRejectionReason.ProcessingError] = "ED05",
        [PaymentRejectionReason.InvalidPurpose] = "FF07",
        [PaymentRejectionReason.InvalidEndToEndIdentifier] = "FF08",
        [PaymentRejectionReason.SuspectedFraud] = "FRAD",
        [PaymentRejectionReason.DetailsIncompatibleWithCharge] = "INDT",
        [PaymentRejectionReason.UnknownFacilitatorParticipant] = "MD01",
        [PaymentRejectionReason.UnknownPayerParticipant] = "RC09",
        [PaymentRejectionReason.UnknownReceiverParticipant] = "RC10",
        [PaymentRejectionReason.SanctionedPayer] = "RR04",
        [PaymentRejectionReason.InvalidTaxInformation] = "RR06",
        [PaymentRejectionReason.ReturnNotRelatedToService] = "SL02",
        [PaymentRejectionReason.UnduePayment] = "UPAY"
    };

    private static readonly Dictionary<TransactionStatus, string> StatusCodes = new()
    {
        [TransactionStatus.AcceptedByReceiver] = "ACSP",
        [TransactionStatus.Rejected] = "RJCT",
        [TransactionStatus.SettledForReceiver] = "ACCC",
        [TransactionStatus.SettledForPayer] = "ACSC"
    };

    private static readonly Dictionary<PaymentPriority, string> PriorityCodes = new()
    {
        [PaymentPriority.High] = "HIGH",
        [PaymentPriority.Normal] = "NORM"
    };

    private static readonly Dictionary<PaymentServiceLevel, string> ServiceLevelCodes = new()
    {
        [PaymentServiceLevel.Instant] = "PAGPRI",
        [PaymentServiceLevel.InstantWithFraudAnalysis] = "PAGFRD",
        [PaymentServiceLevel.Scheduled] = "PAGAGD"
    };

    private static readonly Dictionary<AccountType, string> AccountTypeCodes = new()
    {
        [AccountType.Checking] = "CACC",
        [AccountType.Savings] = "SVGS",
        [AccountType.Payment] = "TRAN",
        [AccountType.Salary] = "SLRY"
    };

    private static readonly Dictionary<string, PaymentRejectionReason> Reasons = Invert(ReasonCodes);
    private static readonly Dictionary<string, TransactionStatus> Statuses = Invert(StatusCodes);
    private static readonly Dictionary<string, PaymentPriority> Priorities = Invert(PriorityCodes);
    private static readonly Dictionary<string, PaymentServiceLevel> ServiceLevels = Invert(ServiceLevelCodes);

    private static Dictionary<string, TEnum> Invert<TEnum>(Dictionary<TEnum, string> codes)
        where TEnum : struct, Enum =>
        codes.ToDictionary(pair => pair.Value, pair => pair.Key);
}
