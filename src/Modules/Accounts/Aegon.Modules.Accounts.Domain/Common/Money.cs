using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Common;

public sealed record Money
{
    public decimal Amount { get; }
    public Currency Currency { get; }

    private Money(decimal amount, Currency currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public static Result<Money> Create(decimal amount, Currency currency)
    {
        if (amount < 0)
        {
            return MoneyErrors.NegativeAmount;
        }

        if (decimal.Round(amount, 2) != amount)
        {
            return MoneyErrors.InvalidScale;
        }

        return new Money(amount, currency);
    }

    public static Money Zero(Currency currency) =>
        new(0, currency);

    public Result<Money> Sum(Money other)
    {
        if (other.Currency != Currency)
        {
            return MoneyErrors.ConcurrentCurrencies;
        }

        return Create(Amount + other.Amount, Currency);
    }

    public Result<Money> Subtract(Money other)
    {
        if (other.Currency != Currency)
        {
            return MoneyErrors.ConcurrentCurrencies;
        }

        return Create(Amount - other.Amount, Currency);
    }
}