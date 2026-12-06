using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Accounts;

public sealed record Agency
{
    public const int Length = 4;

    public static readonly Agency Default = new("0001");

    public string Value { get; }

    private Agency(string value)
    {
        Value = value;
    }

    public static Result<Agency> Create(string value)
    {
        if (value.Length != Length
            || !value.All(char.IsAsciiDigit))
        {
            return AgencyErrors.Invalid;
        }

        return new Agency(value);
    }

    public override string ToString() => Value;
}
