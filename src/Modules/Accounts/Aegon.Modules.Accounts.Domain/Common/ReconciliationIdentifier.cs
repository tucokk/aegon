using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Common;

public sealed record ReconciliationIdentifier
{
    public const int MaxLength = 64;

    public string Value { get; }

    private ReconciliationIdentifier(string value)
    {
        Value = value;
    }

    public static Result<ReconciliationIdentifier> Create(string? value)
    {
        string? trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return ReconciliationIdentifierErrors.Required;
        }

        if (trimmed.Length > MaxLength)
        {
            return ReconciliationIdentifierErrors.TooLong(MaxLength);
        }

        return new ReconciliationIdentifier(trimmed);
    }

    public override string ToString() => Value;
}
