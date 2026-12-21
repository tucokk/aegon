using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Domain.Payments;

public static class EndToEndIdentifierErrors
{
    public static Error InvalidFormat => Error.Validation(
        "EndToEndIdentifier.InvalidFormat",
        "The end-to-end identifier must be E + ISPB + yyyyMMddHHmm + 11 alphanumeric characters.");
}
