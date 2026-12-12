using Aegon.Common.Application.Data;
using Aegon.Common.Application.EventBus;
using Aegon.Common.Infrastructure.Inbox;
using Aegon.Common.Infrastructure.Serialization;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Aegon.Modules.Accounts.Infrastructure.Inbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Newtonsoft.Json;
using Quartz;

namespace Aegon.Modules.Accounts.IntegrationTests.Inbox;

public sealed class InboxTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task ProcessInboxJob_Should_MarkPendingMessageAsProcessed()
    {
        // Arrange
        await ClearMessagesAsync();

        var integrationEvent = new TestIntegrationEvent(Guid.NewGuid(), DateTime.UtcNow);

        await InsertInboxMessageAsync(
            integrationEvent.Id,
            nameof(TestIntegrationEvent),
            JsonConvert.SerializeObject(integrationEvent, SerializerSettings.Instance),
            integrationEvent.OccurredAtUtc);

        // Act
        MessageSnapshot? message = await WaitForStatusAsync(integrationEvent.Id, InboxMessageStatus.Processed);

        // Assert
        message.ShouldNotBeNull();
        message.Status.ShouldBe(InboxMessageStatus.Processed);
        message.ProcessedAtUtc.ShouldNotBeNull();
        message.Error.ShouldBeNull();
    }

    [Fact]
    public async Task ProcessInboxJob_Should_MarkMessageWithInvalidContentAsFailed()
    {
        // Arrange
        await ClearMessagesAsync();

        Guid messageId = Guid.NewGuid();

        await InsertInboxMessageAsync(messageId, nameof(TestIntegrationEvent), "{\"invalid\":true}", DateTime.UtcNow);

        // Act
        MessageSnapshot? message = await WaitForStatusAsync(messageId, InboxMessageStatus.Failed);

        // Assert
        message.ShouldNotBeNull();
        message.Status.ShouldBe(InboxMessageStatus.Failed);
        message.Attempts.ShouldBe(1);
        message.Error.ShouldNotBeNullOrWhiteSpace();
        message.NextAttemptAtUtc.ShouldNotBeNull();
        message.ProcessedAtUtc.ShouldBeNull();
    }

    [Fact]
    public async Task IdempotentIntegrationEventHandler_Should_HandleSameEventOnlyOnce()
    {
        // Arrange
        using IServiceScope scope = factory.Services.CreateScope();
        var decorated = new CountingHandler();
        var handler = new IdempotentIntegrationEventHandler<TestIntegrationEvent>(
            decorated,
            scope.ServiceProvider.GetRequiredService<IDbConnectionFactory>());

        var integrationEvent = new TestIntegrationEvent(Guid.NewGuid(), DateTime.UtcNow);

        // Act
        await handler.Handle(integrationEvent);
        await handler.Handle(integrationEvent);

        // Assert
        decorated.Calls.ShouldBe(1);

        AccountsDbContext dbContext = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        int consumers = await dbContext.Set<InboxMessageConsumer>()
            .AsNoTracking()
            .CountAsync(consumer => consumer.InboxMessageId == integrationEvent.Id);

        consumers.ShouldBe(1);
    }

    [Fact]
    public async Task IdempotentIntegrationEventHandler_Should_HandleDifferentEventsSeparately()
    {
        // Arrange
        using IServiceScope scope = factory.Services.CreateScope();
        var decorated = new CountingHandler();
        var handler = new IdempotentIntegrationEventHandler<TestIntegrationEvent>(
            decorated,
            scope.ServiceProvider.GetRequiredService<IDbConnectionFactory>());

        // Act
        await handler.Handle(new TestIntegrationEvent(Guid.NewGuid(), DateTime.UtcNow));
        await handler.Handle(new TestIntegrationEvent(Guid.NewGuid(), DateTime.UtcNow));

        // Assert
        decorated.Calls.ShouldBe(2);
    }

    private async Task InsertInboxMessageAsync(Guid id, string type, string content, DateTime occurredAtUtc)
    {
        using IServiceScope scope = factory.Services.CreateScope();
        AccountsDbContext dbContext = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();

        dbContext.Set<InboxMessage>().Add(new InboxMessage
        {
            Id = id,
            Type = type,
            Content = content,
            OccurredAtUtc = occurredAtUtc
        });

        await dbContext.SaveChangesAsync();
    }

    // The scheduler is not started in this project, so the job is executed directly.
    private async Task<MessageSnapshot?> WaitForStatusAsync(Guid id, InboxMessageStatus expected)
    {
        using IServiceScope scope = factory.Services.CreateScope();

        var job = ActivatorUtilities.CreateInstance<ProcessInboxJob>(scope.ServiceProvider);
        await job.Execute(Substitute.For<IJobExecutionContext>());

        AccountsDbContext dbContext = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();

        return await dbContext.Set<InboxMessage>()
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
            "TRUNCATE TABLE accounts.inbox_messages, accounts.inbox_message_consumers;"));

    private sealed record MessageSnapshot(
        InboxMessageStatus Status,
        int Attempts,
        DateTime? ProcessedAtUtc,
        DateTime? NextAttemptAtUtc,
        string? Error);

    private sealed class CountingHandler : IntegrationEventHandler<TestIntegrationEvent>
    {
        public int Calls { get; private set; }

        public override Task Handle(TestIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.CompletedTask;
        }
    }
}
