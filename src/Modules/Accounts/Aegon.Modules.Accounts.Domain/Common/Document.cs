using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Common;

public sealed record Document
{
    private const int CpfLength = 11;

    public string Value { get; }

    private Document(string value)
    {
        Value = value;
    }

    public static Result<Document> Create(string value)
    {
        if (!IsValid(value))
        {
            return DocumentErrors.InvalidFormat;
        }

        return new Document(value);
    }

    public static bool IsValid(string value)
    {
        if (!HasValidShape(value))
        {
            return false;
        }

        var values = ToValues(value);

        return CheckDigit(values, 9) == values[9]
            && CheckDigit(values, 10) == values[10];
    }

    private static bool HasValidShape(string value) =>
        value.Length == CpfLength
        && value.All(char.IsAsciiDigit)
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

    public override string ToString() => Value;
}
