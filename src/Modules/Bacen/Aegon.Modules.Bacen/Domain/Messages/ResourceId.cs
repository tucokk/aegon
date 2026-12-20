using System.Security.Cryptography;
using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Domain.Messages;

// Manual das Interfaces de Comunicação 1.12, section 2.2.1.3: up to 32 Base64 characters (24 bytes)
public sealed record ResourceId
{
    public const int Length = 32;

    private const int SizeInBytes = 24;

    public string Value { get; }

    private ResourceId(string value) => Value = value;

    public static ResourceId New() => 
        new(Convert.ToBase64String(RandomNumberGenerator.GetBytes(SizeInBytes)));

    public static Result<ResourceId> Create(string? value)
    {
        if (!IsValid(value))
        {
            return ResourceIdErrors.InvalidFormat;
        }

        return new ResourceId(value!);
    }

    public static bool IsValid(string? value)
    {
        Span<byte> bytes = stackalloc byte[SizeInBytes];

        return value is { Length: Length } &&
               Convert.TryFromBase64String(value, bytes, out int written) &&
               written == SizeInBytes;
    }

    public override string ToString() => Value;
}
