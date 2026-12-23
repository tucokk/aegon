namespace Aegon.Modules.Bacen.Domain.Payments;

public sealed record PaymentOrder(
    EndToEndIdentifier EndToEndIdentifier,
    Ispb SenderIspb,
    Ispb PayerIspb,
    Ispb ReceiverIspb,
    decimal Amount,
    PaymentPriority Priority,
    PaymentServiceLevel ServiceLevel,
    OriginalInstruction OriginalInstruction,
    DateTime AcceptedAtUtc);
