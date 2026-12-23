namespace Aegon.Common.Infrastructure.Outbox;

public sealed class OutboxMessage
{
    public Guid Id { get; init; }
    public string Type { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public DateTime OccurredAtUtc { get; init; }
    public string? TraceContext { get; init; }
    public OutboxMessageStatus Status { get; private set; } = OutboxMessageStatus.Pending;
    public int Attempts { get; private set; }
    public DateTime? ProcessedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public DateTime? NextAttemptAtUtc { get; private set; }
    public string? Error { get; private set; }

    public static OutboxMessage Rehydrate(Guid id, int attempts) =>
        new() { Id = id, Attempts = attempts };

    public bool IsMaxAttemptsExceeded(int maxAttempts) => Attempts >= maxAttempts;

    public void MarkAsProcessed(DateTime utcNow)
    {
        Status = OutboxMessageStatus.Processed;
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
            Status = OutboxMessageStatus.Cancelled;
            NextAttemptAtUtc = null;
        }
        else
        {
            Status = OutboxMessageStatus.Failed;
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
