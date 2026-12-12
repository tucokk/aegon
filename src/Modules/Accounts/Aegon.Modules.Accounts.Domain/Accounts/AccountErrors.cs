using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Accounts;

public static class AccountErrors
{
    public static Error NotFound(Agency agency, AccountNumber number) => Error.NotFound(
        "Accounts.NotFound",
        $"No account was found for agency {agency} and number {number}.");

    public static Error ConcurrentUpdate => Error.Conflict(
        "Accounts.ConcurrentUpdate",
        "The account was changes by another operation. Try again.");
}