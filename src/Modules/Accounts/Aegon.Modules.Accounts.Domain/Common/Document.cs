using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Common;

public sealed record Document
{
    private const int CpfLength = 11;
    private const int CnpjLength = 14;
    private const int CnpjBaseLength = 12;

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
        if (ValidateAsCpf(value))
        {
            return new Document(value, DocumentType.CPF);
        }

        if (ValidateAsCnpj(value))
        {
            return new Document(value, DocumentType.CNPJ);
        }

        return DocumentErrors.InvalidFormat;
    }

    public static bool IsValid(string value) =>
        ValidateAsCpf(value) || ValidateAsCnpj(value);

    public static bool IsCpf(string value) =>
        ValidateAsCpf(value);

    public static bool IsCnpj(string value) =>
        ValidateAsCnpj(value);

    private static bool ValidateAsCpf(string value)
    {
        if (!HasValidCpfShape(value))
        {
            return false;
        }

        var values = ToValues(value);

        return CpfCheckDigit(values, 9) == values[9]
            && CpfCheckDigit(values, 10) == values[10];
    }

    private static bool ValidateAsCnpj(string value)
    {
        if (!HasValidCnpjShape(value))
        {
            return false;
        }

        var values = ToValues(value);

        return CnpjCheckDigit(values, CnpjFirstWeights) == values[12]
            && CnpjCheckDigit(values, CnpjSecondWeights) == values[13];
    }
    
    private static bool HasValidCpfShape(string value) =>
        value.Length == CpfLength
        && value.All(char.IsAsciiDigit)
        && value.Any(c => c != value[0]);
    
    private static bool HasValidCnpjShape(string value) =>
        value.Length == CnpjLength
        && value[..CnpjBaseLength].All(c => char.IsAsciiDigit(c) || char.IsAsciiLetterUpper(c))
        && value[CnpjBaseLength..].All(char.IsAsciiDigit)
        && value.Any(c => c != value[0]);
    
    private static int[] ToValues(string value) =>
        value.Select(c => c - '0').ToArray();
    
    private static int CpfCheckDigit(int[] values, int count)
    {
        var sum = 0;
        for (var i = 0; i < count; i++)
        {
            sum += values[i] * (count + 1 - i);
        }

        var remainder = sum * 10 % 11;
        return remainder == 10 ? 0 : remainder;
    }
    
    private static int CnpjCheckDigit(int[] values, int[] weights)
    {
        var sum = 0;
        for (var i = 0; i < weights.Length; i++)
        {
            sum += values[i] * weights[i];
        }

        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }

    public override string ToString() => Value;
}
