using System.Globalization;
using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Common;

public sealed record Money
{
    public const int DecimalPlaces = 2;
    
    public decimal Amount { get; }
    
    private Money(decimal amount) => Amount = amount;

    public static Money Zero => new(0m);

    public static Result<Money> Create(decimal amount)
    {
        if (decimal.Round(amount, DecimalPlaces) != amount)
        {
            return MoneyErrors.TooManyDecimalPlaces(DecimalPlaces);
        }

        if (amount < 0)
        {
            return MoneyErrors.Negative;
        }

        return new Money(amount);
    }

    public bool IsZero => Amount == 0m;
    
    public override string ToString() => 
        Amount.ToString("F2", CultureInfo.InvariantCulture);

    public static Money operator -(Money left, Money right)
    {
        decimal result = left.Amount - right.Amount;

        if (result < 0)
        {
            throw new InvalidOperationException(
                $"Subtracting {right} from {left} would result in a negative amount.");
        }

        return new Money(result);
    }
    
    public static Money operator +(Money left, Money right) =>
        new(left.Amount + right.Amount);
}