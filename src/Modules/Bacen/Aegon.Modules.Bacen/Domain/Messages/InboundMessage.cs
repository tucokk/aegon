using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Domain.Messages;

public sealed class InboundMessage : Entity
{
    public const int MaxPerRequest = 10;

    private InboundMessage()
    {
    }

    public Guid Id { get; private init; }
    public ResourceId ResourceId { get; private init; } = null!;
    public Ispb Ispb { get; private init; } = null!;
    public byte[] Content { get; private init; } = null!;
    public InboundMessageStatus Status { get; private set; }
    public DateTime ReceivedAtUtc { get; private init; }
    public string? Definition { get; private set; }
    public DateTime? ProcessedAtUtc { get; private set; }

    public static InboundMessage Receive(Ispb ispb, byte[] content, DateTime utcNow)
    {
        var message = new InboundMessage
        {
            Id = Guid.CreateVersion7(),
            ResourceId = ResourceId.New(),
            Ispb = ispb,
            Content = content,
            Status = InboundMessageStatus.Received,
            ReceivedAtUtc = utcNow
        };

        message.Raise(new InboundMessageReceivedDomainEvent(message.Id));

        return message;
    }

    public Result Accept(string definition, DateTime utcNow)
    {
        Result result = Process(InboundMessageStatus.Accepted, definition, utcNow);
        if (result.IsSuccess)
        {
            Raise(new InboundMessageAcceptedDomainEvent(Id, definition));
        }

        return result;
    }

    public Result Reject(string? definition, DateTime utcNow) =>
        Process(InboundMessageStatus.Rejected, definition, utcNow);

    private Result Process(InboundMessageStatus status, string? definition, DateTime utcNow)
    {
        if (Status != InboundMessageStatus.Received)
        {
            return InboundMessageErrors.AlreadyProcessed;
        }

        Status = status;
        Definition = definition;
        ProcessedAtUtc = utcNow;

        return Result.Success();
    }
}
