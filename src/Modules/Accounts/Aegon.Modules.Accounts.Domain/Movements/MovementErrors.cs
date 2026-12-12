using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Movements;

public static class MovementErrors
{
    public static Error IdentifierRequired => Error.Validation(
        "Movements.IdentifierRequired",
        "The identifier must be provided.");

    public static Error IdentifierTooLong(int length) => Error.Validation(
        "Movements.IdentifierTooLong",
        $"The identifier cannot exceed {length} characters.");

    public static Error IdentifierAlreadyUsed(string identifier) => Error.Conflict(
        "Movements.IdentifierAlreadyUsed",
        $"The identifier {identifier} was already used with a different amount.");
}