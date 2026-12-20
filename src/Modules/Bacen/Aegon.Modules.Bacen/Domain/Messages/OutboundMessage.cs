using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Domain.Messages;

public sealed class OutboundMessage : Entity
{
    private OutboundMessage()
    {
    }

    public Guid Id { get; private init; }

    public long Sequence { get; private init; }

    public ResourceId ResourceId { get; private init; } = null!;

    public string Ispb { get; private init; } = null!;

    public byte[] Content { get; private init; } = null!;

    public OutboundMessageStatus Status { get; private set; }

    public Guid? StreamId { get; private set; }

    public string? PullToken { get; private set; }

    public DateTime EnqueuedAtUtc { get; private init; }

    public DateTime? DeliveredAtUtc { get; private set; }

    public DateTime? ReadAtUtc { get; private set; }

    public static OutboundMessage Enqueue(string ispb, byte[] content, DateTime utcNow) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            ResourceId = ResourceId.New(),
            Ispb = ispb,
            Content = content,
            Status = OutboundMessageStatus.Pending,
            EnqueuedAtUtc = utcNow
        };

    // Same ResourceId on every delivery (Manual das Interfaces de Comunicação 1.12, section 2.2.2.8)
    public void Deliver(Guid streamId, string pullToken, DateTime utcNow)
    {
        Status = OutboundMessageStatus.Delivered;
        StreamId = streamId;
        PullToken = pullToken;
        DeliveredAtUtc = utcNow;
    }

    public void Release()
    {
        Status = OutboundMessageStatus.Pending;
        StreamId = null;
        PullToken = null;
        DeliveredAtUtc = null;
    }

    public void MarkAsRead(DateTime utcNow)
    {
        Status = OutboundMessageStatus.Read;
        ReadAtUtc = utcNow;
    }
}
