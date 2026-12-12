using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Accounts;

public static class AgencyErrors
{
    public static Error InvalidFormat => Error.Validation(
        "Agencies.InvalidFormat",
        "The agency must have exactly 4 digits.");
}