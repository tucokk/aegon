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

        return new Money(amount);
    }

    public static Money operator -(Money left, Money right) =>
        new(left.Amount - right.Amount);
    
    public override string ToString() => 
        Amount.ToString("F2", CultureInfo.InvariantCulture);
}