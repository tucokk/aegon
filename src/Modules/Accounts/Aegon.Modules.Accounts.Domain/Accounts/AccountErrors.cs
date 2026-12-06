using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Common;

namespace Aegon.Modules.Accounts.Domain.Accounts;

public static class AccountErrors
{
    public static Error InsufficientBalance => Error.Validation(
        "Accounts.InsufficientBalance",
        "Insufficient balance to perform this operation.");

    public static Error HasBalance => Error.Validation(
        "Accounts.HasBalance",
        "The account still has a balance.");
    
    public static Error Blocked => Error.Validation(
        "Accounts.Blocked",
        "The account is blocked or awaiting block.");

    public static Error Closed => Error.Validation(
        "Accounts.Closed",
        "The account is closed or awaiting closing.");
    
    public static Error HasOpenReservations => Error.Validation(
        "Accounts.HasOpenReservations",
        "The account has open reservations.");
    
    public static Error InvalidStatusTransition => Error.Conflict(
        "Accounts.InvalidStatusTransition",
        "Invalid status transition.");

    public static Error ReconciliationIdentifierConflict(ReconciliationIdentifier identifier) => Error.Conflict(
        "Accounts.ReconciliationIdentifierConflict",
        $"There's already a register with provided reconciliation identifier {identifier}");

    public static Error AlreadyExists(Guid customerId) => Error.Conflict(
        "Accounts.AlreadyExists",
        $"There's already an account with the customer ID {customerId}");

    public static Error NotFound(Guid accountId) => Error.NotFound(
        "Accounts.NotFound",
        $"The account with the ID {accountId} was not found.");

    public static Error NotFound(Agency agency, AccountNumber accountNumber) => Error.NotFound(
        "Accounts.NotFound",
        $"The account {agency.Value}/{accountNumber.Sequence}-{accountNumber.Digit} was not found.");
}