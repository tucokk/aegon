using Aegon.Common.Application.Data;
using Aegon.Common.Application.EventBus;
using Aegon.Common.Infrastructure.Inbox;
using Aegon.Common.Infrastructure.Serialization;
using Aegon.Modules.Spi.Infrastructure.Database;
using Aegon.Modules.Spi.Infrastructure.Inbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;

namespace Aegon.Modules.Spi.IntegrationTests.Inbox;

public sealed class InboxTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task ProcessInboxJob_Should_MarkPendingMessageAsProcessed()
    {
        // Arrange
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

        SpiDbContext dbContext = scope.ServiceProvider.GetRequiredService<SpiDbContext>();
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
        SpiDbContext dbContext = scope.ServiceProvider.GetRequiredService<SpiDbContext>();

        dbContext.Set<InboxMessage>().Add(new InboxMessage
        {
            Id = id,
            Type = type,
            Content = content,
            OccurredAtUtc = occurredAtUtc
        });

        await dbContext.SaveChangesAsync();
    }

    // The job runs on an interval (15s in Development), so poll until it picks the message up.
    private async Task<MessageSnapshot?> WaitForStatusAsync(Guid id, InboxMessageStatus expected)
    {
        using IServiceScope scope = factory.Services.CreateScope();
        SpiDbContext dbContext = scope.ServiceProvider.GetRequiredService<SpiDbContext>();

        MessageSnapshot? message = null;
        DateTime deadline = DateTime.UtcNow.Add(Timeout);
        while (DateTime.UtcNow < deadline)
        {
            message = await dbContext.Set<InboxMessage>()
                .AsNoTracking()
                .Where(m => m.Id == id)
                .Select(m => new MessageSnapshot(
                    m.Status,
                    m.Attempts,
                    m.ProcessedAtUtc,
                    m.NextAttemptAtUtc,
                    m.Error))
                .SingleOrDefaultAsync();

            if (message?.Status == expected)
            {
                break;
            }

            await Task.Delay(TimeSpan.FromSeconds(1));
        }

        return message;
    }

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
