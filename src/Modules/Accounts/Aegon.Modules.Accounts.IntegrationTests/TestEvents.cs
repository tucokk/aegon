using Aegon.Common.Application.EventBus;
using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.IntegrationTests;

public sealed class TestDomainEvent(Guid id, DateTime occurredAtUtc) : DomainEvent(id, occurredAtUtc);

public sealed class TestIntegrationEvent(Guid id, DateTime occurredAtUtc) : IntegrationEvent(id, occurredAtUtc);
