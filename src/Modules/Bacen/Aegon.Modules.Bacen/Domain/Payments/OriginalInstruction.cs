using System.Security.Cryptography;
using System.Text;

namespace Aegon.Modules.Bacen.Domain.Payments;

// The transaction as the payer sent it: the SPI forwards it unchanged and does not read it
public sealed record OriginalInstruction
{
    public const int HashLength = 64;

    private OriginalInstruction(string content, string hash)
    {
        Content = content;
        Hash = hash;
    }

    public string Content { get; }
    public string Hash { get; }

    public static OriginalInstruction From(string content) =>
        new(content, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content))));
}
