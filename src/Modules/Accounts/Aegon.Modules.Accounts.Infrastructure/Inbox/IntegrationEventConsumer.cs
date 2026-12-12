using System.Data.Common;
using Dapper;
using MassTransit;
using Newtonsoft.Json;
using Aegon.Common.Application.Data;
using Aegon.Common.Application.EventBus;
using Aegon.Common.Infrastructure.Inbox;
using Aegon.Common.Infrastructure.Serialization;
using Aegon.Modules.Accounts.Infrastructure.Database;

namespace Aegon.Modules.Accounts.Infrastructure.Inbox;

internal sealed class IntegrationEventConsumer<TIntegrationEvent>(IDbConnectionFactory dbConnectionFactory)
    : IConsumer<TIntegrationEvent>
    where TIntegrationEvent : IntegrationEvent
{
    public async Task Consume(ConsumeContext<TIntegrationEvent> context)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(context.CancellationToken);

        TIntegrationEvent integrationEvent = context.Message;

        var inboxMessage = new InboxMessage
        {
            Id = integrationEvent.Id,
            Type = integrationEvent.GetType().Name,
            Content = JsonConvert.SerializeObject(integrationEvent, SerializerSettings.Instance),
            OccurredAtUtc = integrationEvent.OccurredAtUtc
        };

        const string sql =
            $"""
            INSERT INTO {Schemas.Accounts}.inbox_messages(id, type, content, occurred_at_utc, status, attempts)
            VALUES (@Id, @Type, @Content::json, @OccurredAtUtc, @Status, @Attempts)
            """;

        await connection.ExecuteAsync(
            sql,
            new
            {
                inboxMessage.Id,
                inboxMessage.Type,
                inboxMessage.Content,
                inboxMessage.OccurredAtUtc,
                Status = inboxMessage.Status.ToString(),
                inboxMessage.Attempts
            });
    }
}
