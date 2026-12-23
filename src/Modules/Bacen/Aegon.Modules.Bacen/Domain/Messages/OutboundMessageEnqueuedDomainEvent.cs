using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Domain.Messages;

public sealed class OutboundMessageEnqueuedDomainEvent(Guid outboundMessageId) : DomainEvent
{
    public Guid OutboundMessageId { get; init; } = outboundMessageId;
}
