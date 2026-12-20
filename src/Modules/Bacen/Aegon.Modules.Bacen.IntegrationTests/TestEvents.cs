using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.IntegrationTests;

public sealed class TestDomainEvent(Guid id, DateTime occurredAtUtc) : DomainEvent(id, occurredAtUtc);
