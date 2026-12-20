using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Domain.Messages;

public sealed class InboundMessage : Entity
{
    public const int IspbLength = 8;
    public const int MaxPerRequest = 10;

    private InboundMessage()
    {
    }

    public Guid Id { get; private init; }

    public ResourceId ResourceId { get; private init; } = null!;

    public string Ispb { get; private init; } = null!;

    public byte[] Content { get; private init; } = null!;

    public InboundMessageStatus Status { get; private set; }

    public DateTime ReceivedAtUtc { get; private init; }

    public static InboundMessage Receive(string ispb, byte[] content, DateTime utcNow) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            ResourceId = ResourceId.New(),
            Ispb = ispb,
            Content = content,
            Status = InboundMessageStatus.Received,
            ReceivedAtUtc = utcNow
        };
}
