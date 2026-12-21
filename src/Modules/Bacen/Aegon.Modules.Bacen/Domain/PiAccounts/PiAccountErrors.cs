using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Domain.PiAccounts;

public static class PiAccountErrors
{
    public static Error NotFound => Error.NotFound(
        "PiAccount.NotFound",
        "There is no PI account for this ISPB.");

    public static Error AmountMustBePositive => Error.Validation(
        "PiAccount.AmountMustBePositive",
        "The amount must be greater than zero.");

    public static Error InsufficientFunds => Error.Conflict(
        "PiAccount.InsufficientFunds",
        "The available balance does not cover the amount.");
}
