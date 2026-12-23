namespace Aegon.Common.Infrastructure.Inbox;

public sealed class InboxMessage
{
    public Guid Id { get; init; }
    public string Type { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public DateTime OccurredAtUtc { get; init; }
    public string? TraceContext { get; init; }
    public InboxMessageStatus Status { get; private set; } = InboxMessageStatus.Pending;
    public int Attempts { get; private set; }
    public DateTime? ProcessedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public DateTime? NextAttemptAtUtc { get; private set; }
    public string? Error { get; private set; }

    public static InboxMessage Rehydrate(Guid id, int attempts) =>
        new() { Id = id, Attempts = attempts };

    public bool IsMaxAttemptsExceeded(int maxAttempts) => Attempts >= maxAttempts;

    public void MarkAsProcessed(DateTime utcNow)
    {
        Status = InboxMessageStatus.Processed;
        ProcessedAtUtc = utcNow;
        UpdatedAtUtc = utcNow;
        NextAttemptAtUtc = null;
        Error = null;
    }

    public void MarkAsFailed(string error, DateTime utcNow, int maxAttempts, int intervalInSeconds)
    {
        Attempts++;
        Error = error;
        UpdatedAtUtc = utcNow;

        if (IsMaxAttemptsExceeded(maxAttempts))
        {
            Status = InboxMessageStatus.Cancelled;
            NextAttemptAtUtc = null;
        }
        else
        {
            Status = InboxMessageStatus.Failed;
            NextAttemptAtUtc = utcNow.Add(ComputeBackoff(Attempts, intervalInSeconds));
        }
    }

    public static TimeSpan ComputeBackoff(int attempts, int intervalInSeconds)
    {
        double delaySeconds = intervalInSeconds * Math.Pow(2, attempts);
        double cappedSeconds = Math.Min(delaySeconds, TimeSpan.FromHours(1).TotalSeconds);

        return TimeSpan.FromSeconds(cappedSeconds);
    }
}
