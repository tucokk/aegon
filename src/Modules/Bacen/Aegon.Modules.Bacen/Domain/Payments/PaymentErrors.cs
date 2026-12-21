using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Domain.Payments;

public static class PaymentErrors
{
    public static Error NotAwaitingReceiver => Error.Conflict(
        "Payment.NotAwaitingReceiver",
        "The payment is no longer waiting for the receiver.");
}
