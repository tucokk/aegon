namespace Aegon.Common.Infrastructure.Outbox;

public enum OutboxMessageStatus
{
    Pending,
    Processed,
    Failed,
    Cancelled
}
