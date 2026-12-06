using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Common;

public static class MoneyErrors
{
    public static Error ConcurrentCurrencies => Error.Validation(
        "Moneys.ConcurrentCurrencies",
        "The provided currencies do not match.");
    
    public static Error NegativeAmount => Error.Validation(
        "Moneys.NegativeAmount",
        "The provided amount is negative.");
    
    public static Error InvalidScale => Error.Validation(
        "Moneys.InvalidScale",
        "The provided amount must have at most 2 decimal places.");
}