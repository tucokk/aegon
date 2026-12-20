using System.Security.Cryptography;

namespace Aegon.Modules.Bacen.Domain.Streams;

// Opaque: the manual leaves the PI-Pull-Next format to the API (section 2.2.2.1)
public static class PullToken
{
    public const int Length = 32;

    public static string New() => 
        Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(Length / 2));
}
