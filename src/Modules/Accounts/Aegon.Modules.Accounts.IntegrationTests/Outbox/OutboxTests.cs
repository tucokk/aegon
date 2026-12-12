using Aegon.Common.Application.Data;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Common.Infrastructure.Outbox;
using Aegon.Common.Infrastructure.Serialization;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Aegon.Modules.Accounts.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Newtonsoft.Json;
using Quartz;

namespace Aegon.Modules.Accounts.IntegrationTests.Outbox;

public sealed class OutboxTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task ProcessOutboxJob_Should_MarkPendingMessageAsProcessed()
    {
        // Arrange
        await ClearMessagesAsync();

        var domainEvent = new TestDomainEvent(Guid.NewGuid(), DateTime.UtcNow);

        await InsertOutboxMessageAsync(
            domainEvent.Id,
            nameof(TestDomainEvent),
            JsonConvert.SerializeObject(domainEvent, SerializerSettings.Instance),
            domainEvent.OccurredAtUtc);

        // Act
        MessageSnapshot? message = await WaitForStatusAsync(domainEvent.Id, OutboxMessageStatus.Processed);

        // Assert
        message.ShouldNotBeNull();
        message.Status.ShouldBe(OutboxMessageStatus.Processed);
        message.ProcessedAtUtc.ShouldNotBeNull();
        message.Error.ShouldBeNull();
    }

    [Fact]
    public async Task ProcessOutboxJob_Should_MarkMessageWithInvalidContentAsFailed()
    {
        // Arrange
        await ClearMessagesAsync();

        Guid messageId = Guid.NewGuid();

        await InsertOutboxMessageAsync(messageId, nameof(TestDomainEvent), "{\"invalid\":true}", DateTime.UtcNow);

        // Act
        MessageSnapshot? message = await WaitForStatusAsync(messageId, OutboxMessageStatus.Failed);

        // Assert
        message.ShouldNotBeNull();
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
        using IServiceScope scope = factory.Services.CreateScope();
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

        AccountsDbContext dbContext = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        int consumers = await dbContext.Set<OutboxMessageConsumer>()
            .AsNoTracking()
            .CountAsync(consumer => consumer.OutboxMessageId == domainEvent.Id);

        consumers.ShouldBe(1);
    }

    [Fact]
    public async Task IdempotentDomainEventHandler_Should_HandleDifferentEventsSeparately()
    {
        // Arrange
        using IServiceScope scope = factory.Services.CreateScope();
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

    private async Task InsertOutboxMessageAsync(Guid id, string type, string content, DateTime occurredAtUtc)
    {
        using IServiceScope scope = factory.Services.CreateScope();
        AccountsDbContext dbContext = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();

        dbContext.Set<OutboxMessage>().Add(new OutboxMessage
        {
            Id = id,
            Type = type,
            Content = content,
            OccurredAtUtc = occurredAtUtc
        });

        await dbContext.SaveChangesAsync();
    }

    // The scheduler is not started in this project, so the job is executed directly.
    private async Task<MessageSnapshot?> WaitForStatusAsync(Guid id, OutboxMessageStatus expected)
    {
        using IServiceScope scope = factory.Services.CreateScope();

        var job = ActivatorUtilities.CreateInstance<ProcessOutboxJob>(scope.ServiceProvider);
        await job.Execute(Substitute.For<IJobExecutionContext>());

        AccountsDbContext dbContext = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();

        return await dbContext.Set<OutboxMessage>()
            .AsNoTracking()
            .Where(m => m.Id == id)
            .Select(m => new MessageSnapshot(
                m.Status,
                m.Attempts,
                m.ProcessedAtUtc,
                m.NextAttemptAtUtc,
                m.Error))
            .SingleOrDefaultAsync();
    }

    // The database is shared by the collection and the job processes every pending message, so start clean.
    private Task ClearMessagesAsync() =>
        WithDbContextAsync(dbContext => dbContext.Database.ExecuteSqlRawAsync(
            "TRUNCATE TABLE accounts.outbox_messages, accounts.outbox_message_consumers;"));

    private sealed record MessageSnapshot(
        OutboxMessageStatus Status,
        int Attempts,
        DateTime? ProcessedAtUtc,
        DateTime? NextAttemptAtUtc,
        string? Error);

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
