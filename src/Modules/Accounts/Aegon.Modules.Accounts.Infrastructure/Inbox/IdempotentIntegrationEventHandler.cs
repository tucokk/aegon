using Aegon.Common.Infrastructure.Tracing;
using System.Data.Common;
using Dapper;
using Aegon.Common.Application.Data;
using Aegon.Common.Application.EventBus;
using Aegon.Common.Infrastructure.Inbox;
using Aegon.Modules.Accounts.Infrastructure.Database;

namespace Aegon.Modules.Accounts.Infrastructure.Inbox;

public class IdempotentIntegrationEventHandler<TIntegrationEvent>(
    IIntegrationEventHandler<TIntegrationEvent> decorated,
    IDbConnectionFactory dbConnectionFactory) : IntegrationEventHandler<TIntegrationEvent>
    where TIntegrationEvent : IIntegrationEvent
{
    public override async Task Handle(
        TIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        var inboxMessageConsumer = new InboxMessageConsumer(integrationEvent.Id, decorated.GetType().Name);

        if (await InboxConsumerExistsAsync(connection, inboxMessageConsumer))
        {
            return;
        }

        await MessageTracing.TraceHandlerAsync(
            decorated.GetType(),
            () => decorated.Handle(integrationEvent, cancellationToken));

        await InsertInboxConsumerAsync(connection, inboxMessageConsumer);
    }

    private static async Task<bool> InboxConsumerExistsAsync(
        DbConnection connection,
        InboxMessageConsumer inboxMessageConsumer)
    {
        const string sql =
            $"""
            SELECT EXISTS (
                SELECT 1
                FROM {Schemas.Accounts}.inbox_message_consumers
                WHERE 1=1
                    AND inbox_message_id = @InboxMessageId
                    AND name = @Name
            )
            """;

        return await connection.ExecuteScalarAsync<bool>(sql, inboxMessageConsumer);
    }

    private static async Task InsertInboxConsumerAsync(
        DbConnection connection,
        InboxMessageConsumer inboxMessageConsumer)
    {
        const string sql =
            $"""
            INSERT INTO {Schemas.Accounts}.inbox_message_consumers(inbox_message_id, name)
            VALUES (@InboxMessageId, @Name)
            """;

        await connection.ExecuteAsync(sql, inboxMessageConsumer);
    }
}
