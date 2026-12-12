using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Accounts;

public sealed record Agency
{
    public const int Length = 4;
    
    public string Value { get; }
    
    private Agency(string value) => Value = value;

    public static Agency Default => new("0001");

    public static Result<Agency> Create(string? value)
    {
        if (!IsValid(value))
        {
            return AgencyErrors.InvalidFormat;
        }

        return new Agency(value!);
    }
    
    public static bool IsValid(string? value) =>
        value is { Length: Length } && value.All(char.IsAsciiDigit);

    public override string ToString() => Value;
}