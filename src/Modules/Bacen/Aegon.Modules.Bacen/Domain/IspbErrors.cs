using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Domain;

public static class IspbErrors
{
    public static Error InvalidFormat => Error.Validation(
        "Ispb.InvalidFormat",
        "The ISPB is not valid.");
}
