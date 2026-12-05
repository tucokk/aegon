namespace Aegon.Modules.Accounts.Infrastructure.Outbox;

internal sealed class OutboxOptions
{
    public int IntervalInSeconds { get; init; }
    public int BatchSize { get; init; }
    public int MaxAttempts { get; init; }
}
