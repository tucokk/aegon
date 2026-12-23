using Aegon.Common.Application.Tracing;
using System.Diagnostics;
using System.Data;
using System.Data.Common;
using Aegon.Common.Infrastructure.Tracing;
using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Quartz;
using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Data;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Common.Infrastructure.Outbox;
using Aegon.Common.Infrastructure.Serialization;
using Aegon.Modules.Spi.Infrastructure.Database;

namespace Aegon.Modules.Spi.Infrastructure.Outbox;

[DisallowConcurrentExecution]
internal sealed class ProcessOutboxJob(
    IDbConnectionFactory dbConnectionFactory,
    IServiceScopeFactory serviceScopeFactory,
    IOptions<OutboxOptions> outboxOptions,
    ILogger<ProcessOutboxJob> logger,
    IDateTimeProvider dateTimeProvider) : IJob
{
    private const string ModuleName = "Spi";

    public async Task Execute(IJobExecutionContext context)
    {
        DateTime utcNow = dateTimeProvider.UtcNow;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();
        await using DbTransaction transaction = await connection.BeginTransactionAsync();

        var outboxMessages = await GetOutboxMessagesAsync(connection, transaction, utcNow);
        foreach (var outboxMessage in outboxMessages)
        {
            Exception? exception = null;

            using Activity? activity = MessageTracing.StartProcessing(
                ModuleName,
                "outbox",
                outboxMessage.Type,
                outboxMessage.Id,
                outboxMessage.TraceContext);

            try
            {
                IDomainEvent domainEvent = JsonConvert.DeserializeObject<IDomainEvent>(
                    outboxMessage.Content,
                    SerializerSettings.Instance)!;

                using IServiceScope scope = serviceScopeFactory.CreateScope();

                IEnumerable<IDomainEventHandler> domainEventHandlers = DomainEventHandlersFactory.GetHandlers(
                    domainEvent.GetType(),
                    scope.ServiceProvider,
                    Application.AssemblyReference.Assembly);

                foreach (IDomainEventHandler domainEventHandler in domainEventHandlers)
                {
                    await domainEventHandler.Handle(domainEvent);
                }
            }
            catch (Exception caughtException)
            {
                logger.LogError(
                    caughtException,
                    "{Module} - Exception while processing outbox message {MessageId}",
                    ModuleName,
                    outboxMessage.Id);

                activity.RecordException(caughtException);
                exception = caughtException;
            }

            await UpdateOutboxMessageAsync(connection, transaction, outboxMessage, exception, utcNow);
        }

        await transaction.CommitAsync();
    }

    private async Task<IReadOnlyCollection<OutboxMessageResponse>> GetOutboxMessagesAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        DateTime utcNow)
    {
        string sql =
            $"""
             SELECT
                id AS {nameof(OutboxMessageResponse.Id)},
                type AS {nameof(OutboxMessageResponse.Type)},
                content AS {nameof(OutboxMessageResponse.Content)},
                trace_context AS {nameof(OutboxMessageResponse.TraceContext)},
                attempts AS {nameof(OutboxMessageResponse.Attempts)}
             FROM {Schemas.Spi}.outbox_messages
             WHERE status = 'Pending' OR
                   (status = 'Failed' AND
                    attempts < @MaxAttempts AND
                    (next_attempt_at_utc IS NULL OR next_attempt_at_utc <= @UtcNow))
             ORDER BY occurred_at_utc
             LIMIT {outboxOptions.Value.BatchSize}
             FOR UPDATE
             """;

        IEnumerable<OutboxMessageResponse> outboxMessages = await connection.QueryAsync<OutboxMessageResponse>(
            sql,
            new { MaxAttempts = outboxOptions.Value.MaxAttempts, UtcNow = utcNow },
            transaction: transaction);

        return outboxMessages.ToList();
    }

    private async Task UpdateOutboxMessageAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        OutboxMessageResponse outboxMessage,
        Exception? exception,
        DateTime utcNow)
    {
        OutboxMessage message = OutboxMessage.Rehydrate(outboxMessage.Id, outboxMessage.Attempts);

        if (exception is null)
        {
            message.MarkAsProcessed(utcNow);
        }
        else
        {
            message.MarkAsFailed(
                exception.ToString(),
                utcNow,
                outboxOptions.Value.MaxAttempts,
                outboxOptions.Value.IntervalInSeconds);
        }

        string sql =
            $"""
            UPDATE {Schemas.Spi}.outbox_messages SET
                status = @Status,
                attempts = @Attempts,
                processed_at_utc = @ProcessedAtUtc,
                updated_at_utc = @UpdatedAtUtc,
                next_attempt_at_utc = @NextAttemptAtUtc,
                error = @Error
            WHERE id = @Id
            """;

        await connection.ExecuteAsync(
            sql,
            new
            {
                message.Id,
                Status = message.Status.ToString(),
                message.Attempts,
                message.ProcessedAtUtc,
                message.UpdatedAtUtc,
                message.NextAttemptAtUtc,
                message.Error
            },
            transaction: transaction);
    }

    internal sealed record OutboxMessageResponse(Guid Id, string Type, string Content, string? TraceContext, int Attempts);
}