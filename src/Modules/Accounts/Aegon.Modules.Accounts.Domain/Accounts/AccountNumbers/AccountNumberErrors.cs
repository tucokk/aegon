using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Accounts.AccountNumbers;

public static class AccountNumberErrors
{
    public static Error InvalidSequence(int length) => Error.Validation(
        "AccountNumbers.InvalidSequence",
        $"The sequence must have {length} digits.");

    public static Error SequenceOutOfRange(long max) => Error.Validation(
        "AccountNumbers.SequenceOutOfRange",
        $"The sequence must be between 1 and {max}.");

    public static Error InvalidCheckDigit => Error.Validation(
        "AccountNumbers.InvalidCheckDigit",
        "The check digit does not match the sequence.");
}
