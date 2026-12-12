using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Common;

public static class MoneyErrors
{
    public static Error TooManyDecimalPlaces(int maxPlaces) => Error.Validation(
        "Money.TooManyDecimalPlaces",
        $"The amount must have at most {maxPlaces} decimal places.");
}