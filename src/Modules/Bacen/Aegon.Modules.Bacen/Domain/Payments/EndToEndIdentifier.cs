using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Domain.Payments;

// "E" + ISPB of the payer + yyyyMMddHHmm (UTC) + 11 characters (PACS008.xlsx, EndToEndId)
public sealed record EndToEndIdentifier
{
    public const int Length = 32;

    private const string Alphanumerics = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

    private static readonly Regex Pattern = new(
        "^E[0-9A-Z]{8}[0-9]{4}[0-1][0-9][0-3][0-9][0-2][0-9][0-5][0-9][a-zA-Z0-9]{11}$",
        RegexOptions.Compiled);

    private EndToEndIdentifier(string value, DateTime createdAtUtc)
    {
        Value = value;
        CreatedAtUtc = createdAtUtc;
    }

    public string Value { get; }
    public DateTime CreatedAtUtc { get; }

    public static EndToEndIdentifier New(Ispb payerIspb, DateTime utcNow)
    {
        string value = string.Concat(
            "E",
            payerIspb.Value,
            utcNow.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture),
            RandomNumberGenerator.GetString(Alphanumerics, 11));

        return Create(value).Value;
    }

    public static Result<EndToEndIdentifier> Create(string? value)
    {
        if (value is null || !Pattern.IsMatch(value) ||
            !DateTime.TryParseExact(
                value[9..21],
                "yyyyMMddHHmm",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                out DateTime createdAtUtc))
        {
            return EndToEndIdentifierErrors.InvalidFormat;
        }

        return new EndToEndIdentifier(value, createdAtUtc);
    }

    public override string ToString() => Value;
}
