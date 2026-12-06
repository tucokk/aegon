using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Common;

public static class ReconciliationIdentifierErrors
{
    public static Error Required => Error.Validation(
        "ReconciliationIdentifiers.Required",
        "The reconciliation identifier is required.");

    public static Error TooLong(int length) => Error.Validation(
        "ReconciliationIdentifiers.TooLong",
        $"The reconciliation identifier must not exceed {length} characters.");
}
