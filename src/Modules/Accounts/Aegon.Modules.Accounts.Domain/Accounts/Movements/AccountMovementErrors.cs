using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Accounts.Movements;

public static class AccountMovementErrors
{
    public static Error NonPositiveAmount => Error.Validation(
        "AccountMovements.NonPositiveAmount",
        "The amount must be positive.");
}
