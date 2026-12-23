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
using Aegon.Common.Application.EventBus;
using Aegon.Common.Infrastructure.Inbox;
using Aegon.Common.Infrastructure.Serialization;

using Aegon.Modules.Spi.Infrastructure.Database;

namespace Aegon.Modules.Spi.Infrastructure.Inbox;

[DisallowConcurrentExecution]
internal sealed class ProcessInboxJob(
    IDbConnectionFactory dbConnectionFactory,
    IServiceScopeFactory serviceScopeFactory,
    IOptions<InboxOptions> inboxOptions,
    ILogger<ProcessInboxJob> logger,
    IDateTimeProvider dateTimeProvider) : IJob
{
    private const string ModuleName = "Spi";

    public async Task Execute(IJobExecutionContext context)
    {
        DateTime utcNow = dateTimeProvider.UtcNow;

        await using DbConnection connection = await dbConnectionFactory.OpenConnectionAsync();
        await using DbTransaction transaction = await connection.BeginTransactionAsync();

        var inboxMessages = await GetInboxMessagesAsync(connection, transaction, utcNow);
        foreach (var inboxMessage in inboxMessages)
        {
            Exception? exception = null;

            using Activity? activity = MessageTracing.StartProcessing(
                ModuleName,
                "inbox",
                inboxMessage.Type,
                inboxMessage.Id,
                inboxMessage.TraceContext);

            try
            {
                IIntegrationEvent integrationEvent = JsonConvert.DeserializeObject<IIntegrationEvent>(
                    inboxMessage.Content,
                    SerializerSettings.Instance)!;

                using IServiceScope scope = serviceScopeFactory.CreateScope();

                IEnumerable<IIntegrationEventHandler> integrationEventHandlers = IntegrationEventHandlersFactory.GetHandlers(
                    integrationEvent.GetType(),
                    scope.ServiceProvider,
                    Presentation.AssemblyReference.Assembly);

                foreach (IIntegrationEventHandler integrationEventHandler in integrationEventHandlers)
                {
                    await integrationEventHandler.Handle(integrationEvent, context.CancellationToken);
                }
            }
            catch (Exception caughtException)
            {
                logger.LogError(
                    caughtException,
                    "{Module} - Exception while processing inbox message {MessageId}",
                    ModuleName,
                    inboxMessage.Id);

                activity.RecordException(caughtException);
                exception = caughtException;
            }

            await UpdateInboxMessageAsync(connection, transaction, inboxMessage, exception, utcNow);
        }

        await transaction.CommitAsync();
    }

    private async Task<IReadOnlyCollection<InboxMessageResponse>> GetInboxMessagesAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        DateTime utcNow)
    {
        string sql =
            $"""
             SELECT
                id AS {nameof(InboxMessageResponse.Id)},
                type AS {nameof(InboxMessageResponse.Type)},
                content AS {nameof(InboxMessageResponse.Content)},
                trace_context AS {nameof(InboxMessageResponse.TraceContext)},
                attempts AS {nameof(InboxMessageResponse.Attempts)}
             FROM {Schemas.Spi}.inbox_messages
             WHERE status = 'Pending' OR
                   (status = 'Failed' AND
                    attempts < @MaxAttempts AND
                    (next_attempt_at_utc IS NULL OR next_attempt_at_utc <= @UtcNow))
             ORDER BY occurred_at_utc
             LIMIT {inboxOptions.Value.BatchSize}
             FOR UPDATE
             """;

        IEnumerable<InboxMessageResponse> inboxMessages = await connection.QueryAsync<InboxMessageResponse>(
            sql,
            new { MaxAttempts = inboxOptions.Value.MaxAttempts, UtcNow = utcNow },
            transaction: transaction);

        return inboxMessages.ToList();
    }

    private async Task UpdateInboxMessageAsync(
        IDbConnection connection,
        IDbTransaction transaction,
        InboxMessageResponse inboxMessage,
        Exception? exception,
        DateTime utcNow)
    {
        InboxMessage message = InboxMessage.Rehydrate(inboxMessage.Id, inboxMessage.Attempts);

        if (exception is null)
        {
            message.MarkAsProcessed(utcNow);
        }
        else
        {
            message.MarkAsFailed(
                exception.ToString(),
                utcNow,
                inboxOptions.Value.MaxAttempts,
                inboxOptions.Value.IntervalInSeconds);
        }

        string sql =
            $"""
            UPDATE {Schemas.Spi}.inbox_messages SET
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

    internal sealed record InboxMessageResponse(Guid Id, string Type, string Content, string? TraceContext, int Attempts);
}