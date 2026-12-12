using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Common;

public static class MoneyErrors
{
    public static Error TooManyDecimalPlaces(int maxPlaces) => Error.Validation(
        "Money.TooManyDecimalPlaces",
        $"The amount must have at most {maxPlaces} decimal places.");

    public static Error Negative => Error.Validation(
        "Money.Negative",
        "The amount cannot be negative.");
    
    public static Error MustBePositive => Error.Validation(
        "Money.MustBePositive",
        "The amount must be greater than zero.");
}