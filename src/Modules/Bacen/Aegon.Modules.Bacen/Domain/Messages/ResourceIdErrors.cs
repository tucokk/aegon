using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Domain.Messages;

public static class ResourceIdErrors
{
    public static Error InvalidFormat => Error.Validation(
        "ResourceIds.InvalidFormat",
        $"The resource id must have {ResourceId.Length} Base64 characters.");
}
