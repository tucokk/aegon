using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Domain.Messages;

public sealed class InboundMessageAcceptedDomainEvent(Guid inboundMessageId, string definition) : DomainEvent
{
    public Guid InboundMessageId { get; init; } = inboundMessageId;
    public string Definition { get; init; } = definition;
}
