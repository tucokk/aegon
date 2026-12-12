using Aegon.Common.Application.Data;
using Aegon.Common.Application.EventBus;
using Aegon.Common.Infrastructure.Inbox;
using Aegon.Common.Infrastructure.Serialization;
using Aegon.Modules.Example.IntegrationEvents;
using Aegon.Modules.Example.Infrastructure.Database;
using Aegon.Modules.Example.Infrastructure.Inbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;

namespace Aegon.Modules.Example.IntegrationTests.Inbox;

public sealed class InboxTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task ProcessInboxJob_Should_MarkPendingMessageAsProcessed()
    {
        // Arrange
        var integrationEvent = new ItemCreatedIntegrationEvent(
            Guid.NewGuid(),
            DateTime.UtcNow,
            Guid.NewGuid(),
            $"inbox-{Guid.NewGuid():N}");

        await InsertInboxMessageAsync(
            integrationEvent.Id,
            nameof(ItemCreatedIntegrationEvent),
            JsonConvert.SerializeObject(integrationEvent, SerializerSettings.Instance),
            integrationEvent.OccurredAtUtc);

        // Act: the inbox job runs on an interval, so poll until it picks the message up
        InboxMessageSnapshot? message = await WaitForStatusAsync(integrationEvent.Id, InboxMessageStatus.Processed);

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

        await InsertInboxMessageAsync(messageId, nameof(ItemCreatedIntegrationEvent), "{\"invalid\":true}", DateTime.UtcNow);

        // Act
        InboxMessageSnapshot? message = await WaitForStatusAsync(messageId, InboxMessageStatus.Failed);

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
        var decorated = new CountingIntegrationEventHandler();
        var handler = new IdempotentIntegrationEventHandler<ItemCreatedIntegrationEvent>(
            decorated,
            scope.ServiceProvider.GetRequiredService<IDbConnectionFactory>());

        var integrationEvent = new ItemCreatedIntegrationEvent(
            Guid.NewGuid(),
            DateTime.UtcNow,
            Guid.NewGuid(),
            "idempotent");

        // Act
        await handler.Handle(integrationEvent);
        await handler.Handle(integrationEvent);

        // Assert
        decorated.Calls.ShouldBe(1);

        ExampleDbContext dbContext = scope.ServiceProvider.GetRequiredService<ExampleDbContext>();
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
        var decorated = new CountingIntegrationEventHandler();
        var handler = new IdempotentIntegrationEventHandler<ItemCreatedIntegrationEvent>(
            decorated,
            scope.ServiceProvider.GetRequiredService<IDbConnectionFactory>());

        // Act
        await handler.Handle(new ItemCreatedIntegrationEvent(Guid.NewGuid(), DateTime.UtcNow, Guid.NewGuid(), "a"));
        await handler.Handle(new ItemCreatedIntegrationEvent(Guid.NewGuid(), DateTime.UtcNow, Guid.NewGuid(), "b"));

        // Assert
        decorated.Calls.ShouldBe(2);
    }

    private async Task InsertInboxMessageAsync(Guid id, string type, string content, DateTime occurredAtUtc)
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ExampleDbContext dbContext = scope.ServiceProvider.GetRequiredService<ExampleDbContext>();

        dbContext.Set<InboxMessage>().Add(new InboxMessage
        {
            Id = id,
            Type = type,
            Content = content,
            OccurredAtUtc = occurredAtUtc
        });

        await dbContext.SaveChangesAsync();
    }

    private async Task<InboxMessageSnapshot?> WaitForStatusAsync(Guid id, InboxMessageStatus expected)
    {
        using IServiceScope scope = factory.Services.CreateScope();
        ExampleDbContext dbContext = scope.ServiceProvider.GetRequiredService<ExampleDbContext>();

        InboxMessageSnapshot? message = null;
        DateTime deadline = DateTime.UtcNow.Add(Timeout);
        while (DateTime.UtcNow < deadline)
        {
            message = await dbContext.Set<InboxMessage>()
                .AsNoTracking()
                .Where(m => m.Id == id)
                .Select(m => new InboxMessageSnapshot(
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

    private sealed record InboxMessageSnapshot(
        InboxMessageStatus Status,
        int Attempts,
        DateTime? ProcessedAtUtc,
        DateTime? NextAttemptAtUtc,
        string? Error);

    private sealed class CountingIntegrationEventHandler : IntegrationEventHandler<ItemCreatedIntegrationEvent>
    {
        public int Calls { get; private set; }

        public override Task Handle(
            ItemCreatedIntegrationEvent integrationEvent,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.CompletedTask;
        }
    }
}
