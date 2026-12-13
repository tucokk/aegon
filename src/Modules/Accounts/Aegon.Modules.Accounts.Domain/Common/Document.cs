using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Common;

public sealed record Document
{
    public const int CpfLength = 11;
    public const int CnpjLength = 14;

    private const int CnpjBodyLength = 12;

    private static readonly int[] CnpjFirstWeights = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
    private static readonly int[] CnpjSecondWeights = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

    public string Value { get; }
    public DocumentType Type { get; }

    private Document(string value, DocumentType type)
    {
        Value = value;
        Type = type;
    }

    public static Result<Document> Create(string value)
    {
        if (!TryGetType(value, out DocumentType type))
        {
            return DocumentErrors.InvalidFormat;
        }

        return new Document(value, type);
    }

    public static bool IsValid(string value) => TryGetType(value, out _);

    private static bool TryGetType(string value, out DocumentType type)
    {
        switch (value.Length)
        {
            case CpfLength when IsValidCpf(value):
                type = DocumentType.Cpf;
                return true;
            case CnpjLength when IsValidCnpj(value):
                type = DocumentType.Cnpj;
                return true;
            default:
                type = default;
                return false;
        }
    }

    private static bool IsValidCpf(string value)
    {
        if (!HasValidCpfShape(value))
        {
            return false;
        }

        var values = ToValues(value);

        return CheckDigit(values, 9) == values[9]
            && CheckDigit(values, 10) == values[10];
    }

    private static bool HasValidCpfShape(string value) =>
        value.All(char.IsAsciiDigit)
        && value.Any(c => c != value[0]);

    private static int[] ToValues(string value) =>
        value.Select(c => c - '0').ToArray();

    private static int CheckDigit(int[] values, int count)
    {
        var sum = 0;
        for (var i = 0; i < count; i++)
        {
            sum += values[i] * (count + 1 - i);
        }

        var remainder = sum * 10 % 11;
        return remainder == 10 ? 0 : remainder;
    }

    // The CNPJ body accepts digits and uppercase letters; the two check digits are always numeric.
    private static bool IsValidCnpj(string value)
    {
        string body = value[..CnpjBodyLength];

        if (!body.All(c => char.IsAsciiDigit(c) || char.IsAsciiLetterUpper(c))
            || !value[CnpjBodyLength..].All(char.IsAsciiDigit)
            || value.All(c => c == value[0]))
        {
            return false;
        }

        return CnpjCheckDigit(value[..CnpjBodyLength], CnpjFirstWeights) == value[CnpjBodyLength] - '0'
            && CnpjCheckDigit(value[..(CnpjBodyLength + 1)], CnpjSecondWeights) == value[CnpjBodyLength + 1] - '0';
    }

    // Each character counts as its ASCII code minus 48: digits keep their value and 'A' is 17.
    private static int CnpjCheckDigit(string characters, int[] weights)
    {
        var sum = 0;
        for (var i = 0; i < characters.Length; i++)
        {
            sum += (characters[i] - '0') * weights[i];
        }

        int remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }

    public override string ToString() => Value;
}
