namespace Aegon.Modules.Accounts.Infrastructure.Inbox;

internal sealed class InboxOptions
{
    public int IntervalInSeconds { get; init; }
    public int BatchSize { get; init; }
    public int MaxAttempts { get; init; }
}
