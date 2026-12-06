using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Accounts;

public static class AgencyErrors
{
    public static Error Invalid => Error.Validation(
        "Agencies.Invalid",
        $"The agency must have exactly {Agency.Length} digits.");
}
