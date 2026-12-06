using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Accounts.AccountNumbers;

public sealed record AccountNumber
{
    private const int SequenceLength = 8;
    private const int Modulus = 11;
    private const int FirstWeight = 9;
    private const long MaxSequence = 99_999_999;

    public string Sequence { get; }
    public int Digit { get; }

    private AccountNumber(string sequence, int digit)
    {
        Sequence = sequence;
        Digit = digit;
    }

    public static Result<AccountNumber> Create(long sequence)
    {
        if (sequence is < 1 or > MaxSequence)
        {
            return AccountNumberErrors.SequenceOutOfRange(MaxSequence);
        }

        string paddedSequence = sequence.ToString().PadLeft(SequenceLength, '0');

        return new AccountNumber(paddedSequence, CalculateDigit(paddedSequence));
    }

    public static Result<AccountNumber> Parse(string sequence, int digit)
    {
        if (string.IsNullOrWhiteSpace(sequence)
            || sequence.Length != SequenceLength
            || !sequence.All(char.IsAsciiDigit))
        {
            return AccountNumberErrors.InvalidSequence(SequenceLength);
        }

        if (digit != CalculateDigit(sequence))
        {
            return AccountNumberErrors.InvalidCheckDigit;
        }

        return new AccountNumber(sequence, digit);
    }

    // Modulo 11 with weights 9 down to 2, left to right (2 is the weight of the last sequence digit).
    // Remainder 0 or 1 gives 11 or 10, which becomes 0.
    private static int CalculateDigit(string sequence)
    {
        var sum = 0;
        for (var i = 0; i < SequenceLength; i++)
        {
            sum += (sequence[i] - '0') * (FirstWeight - i);
        }

        var digit = Modulus - sum % Modulus;
        return digit >= 10 ? 0 : digit;
    }
}
