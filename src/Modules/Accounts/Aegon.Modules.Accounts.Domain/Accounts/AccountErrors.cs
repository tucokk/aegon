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

    public static Error Blocked => Error.Unprocessable(
        "Accounts.Blocked",
        "The account is blocked and cannot be credited.");

    public static Error AlreadyBlocked => Error.Conflict(
        "Accounts.AlreadyBlocked",
        "The account is already blocked.");

    public static Error NotBlocked => Error.Conflict(
        "Accounts.NotBlocked",
        "The account is not blocked.");

    public static Error Closed => Error.Unprocessable(
        "Accounts.Closed",
        "The account is closed and cannot be credited.");

    public static Error AlreadyClosed => Error.Conflict(
        "Accounts.AlreadyClosed",
        "The account is closed.");

    public static Error HasBalance => Error.Unprocessable(
        "Accounts.HasBalance",
        "The account has a balance and cannot be closed.");
}