using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Common;

namespace Aegon.Modules.Accounts.Domain.Accounts.Reservations;

public static class ReservationErrors
{
    public static Error NonPositiveAmount => Error.Validation(
        "Reservations.NonPositiveAmount",
        "The amount must be positive.");
    
    public static Error InvalidExpiration => Error.Validation(
        "Reservations.InvalidExpiration",
        "The provided expiration is invalid.");
    
    public static Error AlreadyReleased => Error.Conflict(
        "Reservations.AlreadyReleased",
        "The reservation is already released.");
    
    public static Error AlreadyConfirmed => Error.Conflict(
        "Reservations.AlreadyConfirmed",
        "The reservation is already confirmed.");
    
    public static Error NotFound(Guid id) => Error.NotFound(
        "Reservations.NotFound",
        $"No reservation found with ID {id}");
    
    public static Error NotFound(ReconciliationIdentifier reconciliationIdentifier) => Error.NotFound(
        "Reservations.NotFound",
        $"No reservation found with reconciliation identifier {reconciliationIdentifier}");
}