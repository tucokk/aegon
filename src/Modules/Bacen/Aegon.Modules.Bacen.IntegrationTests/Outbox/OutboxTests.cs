using Aegon.Common.Application.Data;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Infrastructure.Outbox;
using Aegon.Common.Infrastructure.Serialization;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;

namespace Aegon.Modules.Bacen.IntegrationTests.Outbox;

public sealed class OutboxTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task ProcessOutboxJob_Should_MarkPendingMessageAsProcessed()
    {
        // Arrange
        var domainEvent = new TestDomainEvent(Guid.NewGuid(), DateTime.UtcNow);

        await InsertOutboxMessageAsync(
            domainEvent.Id,
            JsonConvert.SerializeObject(domainEvent, SerializerSettings.Instance),
            domainEvent.OccurredAtUtc);

        // Act
        await RunProcessOutboxJobAsync();

        // Assert
        OutboxMessage message = await GetOutboxMessageAsync(domainEvent.Id);
        message.Status.ShouldBe(OutboxMessageStatus.Processed);
        message.ProcessedAtUtc.ShouldNotBeNull();
        message.Error.ShouldBeNull();
    }

    [Fact]
    public async Task ProcessOutboxJob_Should_MarkMessageWithInvalidContentAsFailed()
    {
        // Arrange
        Guid messageId = Guid.NewGuid();

        await InsertOutboxMessageAsync(messageId, "{\"invalid\":true}", DateTime.UtcNow);

        // Act
        await RunProcessOutboxJobAsync();

        // Assert
        OutboxMessage message = await GetOutboxMessageAsync(messageId);
        message.Status.ShouldBe(OutboxMessageStatus.Failed);
        message.Attempts.ShouldBe(1);
        message.Error.ShouldNotBeNullOrWhiteSpace();
        message.NextAttemptAtUtc.ShouldNotBeNull();
        message.ProcessedAtUtc.ShouldBeNull();
    }

    [Fact]
    public async Task IdempotentDomainEventHandler_Should_HandleSameEventOnlyOnce()
    {
        // Arrange
        using IServiceScope scope = Factory.Services.CreateScope();
        var decorated = new CountingHandler();
        var handler = new IdempotentDomainEventHandler<TestDomainEvent>(
            decorated,
            scope.ServiceProvider.GetRequiredService<IDbConnectionFactory>());

        var domainEvent = new TestDomainEvent(Guid.NewGuid(), DateTime.UtcNow);

        // Act
        await handler.Handle(domainEvent);
        await handler.Handle(domainEvent);

        // Assert
        decorated.Calls.ShouldBe(1);

        int consumers = await WithDbContextAsync(db => db.Set<OutboxMessageConsumer>()
            .AsNoTracking()
            .CountAsync(consumer => consumer.OutboxMessageId == domainEvent.Id));

        consumers.ShouldBe(1);
    }

    [Fact]
    public async Task IdempotentDomainEventHandler_Should_HandleDifferentEventsSeparately()
    {
        // Arrange
        using IServiceScope scope = Factory.Services.CreateScope();
        var decorated = new CountingHandler();
        var handler = new IdempotentDomainEventHandler<TestDomainEvent>(
            decorated,
            scope.ServiceProvider.GetRequiredService<IDbConnectionFactory>());

        // Act
        await handler.Handle(new TestDomainEvent(Guid.NewGuid(), DateTime.UtcNow));
        await handler.Handle(new TestDomainEvent(Guid.NewGuid(), DateTime.UtcNow));

        // Assert
        decorated.Calls.ShouldBe(2);
    }

    // Quartz is off in the tests, so the job runs here instead of waiting for its interval
    private async Task RunProcessOutboxJobAsync()
    {
        using IServiceScope scope = Factory.Services.CreateScope();
        ProcessOutboxJob job = ActivatorUtilities.CreateInstance<ProcessOutboxJob>(scope.ServiceProvider);

        // The job does not read the Quartz context
        await job.Execute(null!);
    }

    private Task InsertOutboxMessageAsync(Guid id, string content, DateTime occurredAtUtc) =>
        WithDbContextAsync(db =>
        {
            db.Set<OutboxMessage>().Add(new OutboxMessage
            {
                Id = id,
                Type = nameof(TestDomainEvent),
                Content = content,
                OccurredAtUtc = occurredAtUtc
            });

            return db.SaveChangesAsync();
        });

    private Task<OutboxMessage> GetOutboxMessageAsync(Guid id) =>
        WithDbContextAsync(db => db.Set<OutboxMessage>().AsNoTracking().SingleAsync(m => m.Id == id));

    private sealed class CountingHandler : DomainEventHandler<TestDomainEvent>
    {
        public int Calls { get; private set; }

        public override Task Handle(TestDomainEvent domainEvent, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.CompletedTask;
        }
    }
}
