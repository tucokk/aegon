using Aegon.Common.Infrastructure.Outbox;
using Aegon.Modules.Example.Domain.Items;
using Aegon.Modules.Example.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aegon.Modules.Example.IntegrationTests.Outbox;

public sealed class OutboxTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task ProcessOutboxJob_Should_MarkItemCreatedMessageAsProcessed()
    {
        // Arrange
        string name = $"outbox-{Guid.NewGuid():N}";
        DateTime startedAtUtc = DateTime.UtcNow;

        HttpResponseMessage createResponse = await HttpClient.PostAsJsonAsync(
            "items",
            new { name, description = (string?)null });
        createResponse.EnsureSuccessStatusCode();

        using IServiceScope scope = factory.Services.CreateScope();
        ExampleDbContext dbContext = scope.ServiceProvider.GetRequiredService<ExampleDbContext>();

        // Act: the outbox job runs on an interval (15s in Development), so poll until it processes the message
        OutboxMessageStatus? status = null;
        DateTime deadline = DateTime.UtcNow.Add(Timeout);
        while (DateTime.UtcNow < deadline)
        {
            var messages = await dbContext.Set<OutboxMessage>()
                .AsNoTracking()
                .Where(message => message.Type == nameof(ItemCreatedDomainEvent) && message.OccurredOnUtc >= startedAtUtc)
                .Select(message => new { message.Content, message.Status })
                .ToListAsync();

            status = messages.SingleOrDefault(message => message.Content.Contains(name))?.Status;

            if (status == OutboxMessageStatus.Processed)
            {
                break;
            }

            await Task.Delay(TimeSpan.FromSeconds(1));
        }

        // Assert
        status.ShouldBe(OutboxMessageStatus.Processed);
    }
}
