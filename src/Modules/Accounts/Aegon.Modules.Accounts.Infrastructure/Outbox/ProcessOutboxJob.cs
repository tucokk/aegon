using System.Data;
using System.Data.Common;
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

namespace Aegon.Modules.Accounts.Infrastructure.Outbox;

[DisallowConcurrentExecution]
internal sealed class ProcessOutboxJob(
    IDbConnectionFactory dbConnectionFactory,
    IServiceScopeFactory serviceScopeFactory,
    IOptions<OutboxOptions> outboxOptions,
    ILogger<ProcessOutboxJob> logger,
    IDateTimeProvider dateTimeProvider) : IJob
{
    private const string ModuleName = "Accounts";

    public async Task Execute(IJobExecutionContext context)
    {
        DateTime utcNow = dateTimeProvider.UtcNow;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();
        await using DbTransaction transaction = await connection.BeginTransactionAsync();

        var outboxMessages = await GetOutboxMessagesAsync(connection, transaction, utcNow);
        foreach (var outboxMessage in outboxMessages)
        {
            Exception? exception = null;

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
                content AS {nameof(OutboxMessageResponse.Content)},
                attempts AS {nameof(OutboxMessageResponse.Attempts)}
             FROM accounts.outbox_messages
             WHERE status = 'Pending' OR
                   (status = 'Failed' AND
                    attempts < @MaxAttempts AND
                    (next_attempt_on_utc IS NULL OR next_attempt_on_utc <= @UtcNow))
             ORDER BY occurred_on_utc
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

        const string sql =
            """
            UPDATE accounts.outbox_messages SET
                status = @Status,
                attempts = @Attempts,
                processed_on_utc = @ProcessedOnUtc,
                updated_on_utc = @UpdatedOnUtc,
                next_attempt_on_utc = @NextAttemptOnUtc,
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
                message.ProcessedOnUtc,
                message.UpdatedOnUtc,
                message.NextAttemptOnUtc,
                message.Error
            },
            transaction: transaction);
    }

    internal sealed record OutboxMessageResponse(Guid Id, string Content, int Attempts);
}
