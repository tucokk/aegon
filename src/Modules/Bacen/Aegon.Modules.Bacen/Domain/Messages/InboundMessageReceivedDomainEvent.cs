using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Domain.Messages;

public sealed class InboundMessageReceivedDomainEvent(Guid inboundMessageId) : DomainEvent
{
    public Guid InboundMessageId { get; init; } = inboundMessageId;
}
