using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Accounts;

public static class AccountNumberErrors
{
    public static Error OutOfRange(long min, long max) => Error.Failure(
        "AccountNumbers.OutOfRange",
        $"The number must be between {min} and {max}.");
}