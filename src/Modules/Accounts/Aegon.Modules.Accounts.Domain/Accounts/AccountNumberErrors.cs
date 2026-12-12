using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Accounts;

public static class AccountNumberErrors
{
    public static Error OutOfRange(long min, long max) => Error.Failure(
        "AccountNumbers.OutOfRange",
        $"The number must be between {min} and {max}.");
    
    public static Error InvalidFormat => Error.Validation(
        "AccountNumbers.InvalidFormat",
        "The account number must have 8 digits, a hyphen and the check digit (e.g. 00000001-9).");

    public static Error InvalidCheckDigit => Error.Validation(
        "AccountNumbers.InvalidCheckDigit",
        "The check digit of the account number is invalid.");
}