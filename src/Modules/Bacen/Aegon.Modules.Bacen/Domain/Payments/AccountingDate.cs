namespace Aegon.Modules.Bacen.Domain.Payments;

// Res. BCB 195, art. 43: the calendar date in Brasília, or the next business day when it is not one.
// Holidays are not modeled.
public static class AccountingDate
{
    private static readonly TimeSpan BrasiliaOffset = TimeSpan.FromHours(-3);

    public static DateOnly Of(DateTime utcNow)
    {
        var date = DateOnly.FromDateTime(utcNow + BrasiliaOffset);

        return date.DayOfWeek switch
        {
            DayOfWeek.Saturday => date.AddDays(2),
            DayOfWeek.Sunday => date.AddDays(1),
            _ => date
        };
    }
}
