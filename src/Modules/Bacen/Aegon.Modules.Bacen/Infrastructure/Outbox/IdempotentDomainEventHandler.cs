using System.Data.Common;
using Aegon.Common.Application.Data;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Common.Infrastructure.Outbox;
using Aegon.Common.Infrastructure.Tracing;
using Aegon.Modules.Bacen.Database;
using Dapper;

namespace Aegon.Modules.Bacen.Infrastructure.Outbox;

public class IdempotentDomainEventHandler<TDomainEvent>(
    IDomainEventHandler<TDomainEvent> decorated,
    IDbConnectionFactory dbConnectionFactory) : DomainEventHandler<TDomainEvent>
    where TDomainEvent : IDomainEvent
{
    public override async Task Handle(TDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync(cancellationToken);

        // Every slice names its handler Handler, so only the full name tells two handlers of the same event apart
        var outboxMessageConsumer = new OutboxMessageConsumer(domainEvent.Id, decorated.GetType().FullName!);

        if (await OutboxConsumerExistsAsync(connection, outboxMessageConsumer))
        {
            return;
        }
        
        await MessageTracing.TraceHandlerAsync(
            decorated.GetType(),
            () => decorated.Handle(domainEvent, cancellationToken));
        
        await InsertOutboxConsumerAsync(connection, outboxMessageConsumer);
    }

    private static async Task<bool> OutboxConsumerExistsAsync(
        DbConnection connection,
        OutboxMessageConsumer outboxMessageConsumer)
    {
        const string sql =
            $"""
            SELECT EXISTS (
                SELECT 1
                FROM {Schemas.Bacen}.outbox_message_consumers
                WHERE 1=1
                    AND outbox_message_id = @OutboxMessageId
                    AND name = @Name
            )
            """;

        return await connection.ExecuteScalarAsync<bool>(sql, outboxMessageConsumer);
    }

    private static async Task InsertOutboxConsumerAsync(
        DbConnection connection,
        OutboxMessageConsumer outboxMessageConsumer)
    {
        const string sql =
            $"""
            INSERT INTO {Schemas.Bacen}.outbox_message_consumers(outbox_message_id, name)
            VALUES (@OutboxMessageId, @Name)
            """;
        
        await connection.ExecuteAsync(sql, outboxMessageConsumer);
    }
}