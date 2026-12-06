using Aegon.Modules.Accounts.Domain.Accounts;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Aegon.Modules.Accounts.Infrastructure.Database.Converters;

/// <summary>Stores the number as 9 characters: 8 digits of sequence followed by the check digit.</summary>
internal sealed class AccountNumberConverter()
    : ValueConverter<AccountNumber, string>(
        number => number.Sequence + number.Digit,
        value => AccountNumber.Parse(value.Substring(0, 8), value[8] - '0').Value)
{
    internal const int Length = 9;
}
