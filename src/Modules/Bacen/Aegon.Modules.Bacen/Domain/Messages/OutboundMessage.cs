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
    public Ispb Ispb { get; private init; } = null!;
    public string? Definition { get; private init; }
    public byte[] Content { get; private init; } = null!;
    public OutboundMessageStatus Status { get; private set; }
    public Guid? StreamId { get; private set; }
    public string? PullToken { get; private set; }
    public DateTime EnqueuedAtUtc { get; private init; }
    public DateTime? DeliveredAtUtc { get; private set; }
    public DateTime? ReadAtUtc { get; private set; }
    public DateTime? ReturnedAtUtc { get; private set; }

    // Definition: the message type, when known (e.g. pacs.008.spi.1.16)
    public static OutboundMessage Enqueue(Ispb ispb, string? definition, byte[] content, DateTime utcNow)
    {
        var message = new OutboundMessage
        {
            Id = Guid.CreateVersion7(),
            ResourceId = ResourceId.New(),
            Ispb = ispb,
            Definition = definition,
            Content = content,
            Status = OutboundMessageStatus.Pending,
            EnqueuedAtUtc = utcNow
        };

        message.Raise(new OutboundMessageEnqueuedDomainEvent(message.Id));

        return message;
    }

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

    // A confirmed message that goes out again, as the SPI may do (section 2.2.2.8): once per message
    public bool ReturnToQueue(DateTime utcNow)
    {
        if (ReturnedAtUtc is not null)
        {
            return false;
        }

        ReturnedAtUtc = utcNow;
        Release();

        return true;
    }

    public void MarkAsRead(DateTime utcNow)
    {
        Status = OutboundMessageStatus.Read;
        ReadAtUtc = utcNow;
    }
}
