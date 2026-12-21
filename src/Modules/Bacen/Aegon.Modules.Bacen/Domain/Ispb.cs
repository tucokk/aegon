using System.Text.RegularExpressions;
using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Domain;

// Identifies a participant: ISPBType of the catalog 5.13.2
public sealed record Ispb
{
    public const int Length = 8;

    private static readonly Regex Pattern = new("^[0-9A-Z]{8}$", RegexOptions.Compiled);

    private Ispb(string value) => Value = value;

    public string Value { get; }

    public static Result<Ispb> Create(string? value)
    {
        if (!IsValid(value))
        {
            return IspbErrors.InvalidFormat;
        }

        return new Ispb(value!);
    }

    public static bool IsValid(string? value) => value is not null && Pattern.IsMatch(value);

    public override string ToString() => Value;
}
