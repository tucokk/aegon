using Aegon.Modules.Accounts.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aegon.Modules.Accounts.Infrastructure.Database;

internal static class MoneyMapping
{
    /// <summary>
    /// Maps the amount to <paramref name="columnName"/> and the currency to
    /// <c>{columnName}_currency</c>, so the columns are named after the property (e.g. balance, balance_currency).
    /// </summary>
    internal static void Configure(ComplexPropertyBuilder<Money> money, string columnName)
    {
        money.Property(m => m.Amount)
            .HasColumnName(columnName)
            .HasPrecision(19, 2)
            .IsRequired();

        money.Property(m => m.Currency)
            .HasColumnName($"{columnName}_currency")
            .HasConversion<string>()
            .HasMaxLength(3)
            .IsRequired();
    }
}
