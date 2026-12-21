using System.Globalization;
using Aegon.Modules.Bacen.Domain.Payments;

namespace Aegon.Modules.Bacen.UnitTests.Domain;

public sealed class AccountingDateTests
{
    [Theory]
    [InlineData("2026-12-21T15:00:00Z", "2026-12-21")]
    [InlineData("2026-12-22T02:00:00Z", "2026-12-21")]
    [InlineData("2026-12-19T15:00:00Z", "2026-12-21")]
    [InlineData("2026-12-20T15:00:00Z", "2026-12-21")]
    [InlineData("2026-12-19T02:00:00Z", "2026-12-18")]
    public void Of_Should_UseTheBrasiliaDateAndMoveWeekendsToMonday(string utcNow, string expected)
    {
        // Act
        DateOnly date = AccountingDate.Of(DateTime.Parse(utcNow, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal));

        // Assert
        date.ShouldBe(DateOnly.Parse(expected, CultureInfo.InvariantCulture));
    }
}
