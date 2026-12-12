using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Accounts;

public sealed record AccountNumber
{
    public const int NumberLength = 8;
    public const long MinNumber = 1;
    public const long MaxNumber = 99_999_999;

    private const int DecimalBase = 10;
    private const int Modulus = 11;
    private const int FirstWeight = 2;

    public long Number { get; }
    public int Digit { get; }

    private AccountNumber(long number, int digit)
    {
        Number = number;
        Digit = digit;
    }

    public static Result<AccountNumber> Create(long number)
    {
        if (number is < MinNumber or > MaxNumber)
        {
            return AccountNumberErrors.OutOfRange(MinNumber, MaxNumber);
        }

        int digit = CalculateCheckDigit(number);

        return new AccountNumber(number, digit);
    }

    // Modulo 11 with weights 2..9 applied from the rightmost digit; a result of 10 or 11 becomes 0.
    private static int CalculateCheckDigit(long number)
    {
        var sum = 0;

        for (var weight = FirstWeight; weight < FirstWeight + NumberLength; weight++)
        {
            sum += (int)(number % DecimalBase) * weight;
            number /= DecimalBase;
        }

        int digit = Modulus - sum % Modulus;

        return digit >= DecimalBase ? 0 : digit;
    }

    public override string ToString() =>
        $"{Number.ToString($"D{NumberLength}")}-{Digit}";
}