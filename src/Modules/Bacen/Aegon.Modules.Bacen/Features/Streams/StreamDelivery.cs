using System.Diagnostics;
using Aegon.Common.Application.Clock;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.Streams;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.Features.Streams;

// Manual das Interfaces de Comunicação 1.12, sections 2.2.2.7 and 2.2.2.8
internal sealed class StreamDelivery(
    BacenDbContext dbContext,
    IDateTimeProvider dateTimeProvider,
    IOptions<StreamOptions> options)
{
    // SKIP LOCKED keeps two streams of the same ISPB from taking the same message.
    // A delivered message that was never acknowledged becomes available again after the redelivery timeout.
    private static readonly string ClaimSql = $$"""
        SELECT 
            *
        FROM {{Schemas.Bacen}}.outbound_messages
        WHERE 1=1
            AND ispb = {0}
            AND (
                status = '{{nameof(OutboundMessageStatus.Pending)}}'
                OR (status = '{{nameof(OutboundMessageStatus.Delivered)}}' AND delivered_at_utc < {1})
            )
        ORDER BY sequence
        LIMIT {2}
        FOR UPDATE SKIP LOCKED
        """;

    public StreamOptions Options => options.Value;

    public async Task AcknowledgeAsync(OutboundStream stream, string pullToken, CancellationToken cancellationToken)
    {
        DateTime utcNow = dateTimeProvider.UtcNow;

        List<OutboundMessage> delivered = await DeliveredWith(stream, pullToken).ToListAsync(cancellationToken);
        foreach (OutboundMessage message in delivered)
        {
            message.MarkAsRead(utcNow);
        }
    }

    // The PSP may change Accept between reads: what does not fit this answer goes back to the queue,
    // otherwise the next read would confirm messages the PSP never got
    public async Task<StreamRead> RedeliverAsync(OutboundStream stream, int maxMessages, CancellationToken cancellationToken)
    {
        DateTime utcNow = dateTimeProvider.UtcNow;

        List<OutboundMessage> delivered = await DeliveredWith(stream, stream.CurrentToken)
            .OrderBy(m => m.Sequence)
            .ToListAsync(cancellationToken);

        List<OutboundMessage> redelivered = delivered.Take(maxMessages).ToList();
        foreach (OutboundMessage message in redelivered)
        {
            message.Deliver(stream.Id, stream.CurrentToken, utcNow);
        }

        foreach (OutboundMessage message in delivered.Skip(maxMessages))
        {
            message.Release();
        }

        stream.Touch(utcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ToRead(stream, redelivered);
    }

    public async Task<StreamRead> ReadAsync(OutboundStream stream, int maxMessages, CancellationToken cancellationToken)
    {
        await dbContext.SaveChangesAsync(cancellationToken);

        var waiting = Stopwatch.StartNew();

        while (true)
        {
            List<OutboundMessage> claimed = await TryClaimAsync(stream, maxMessages, cancellationToken);
            if (claimed.Count > 0)
            {
                return ToRead(stream, claimed);
            }

            if (waiting.Elapsed >= Options.WaitTimeout)
            {
                stream.Touch(dateTimeProvider.UtcNow);
                await dbContext.SaveChangesAsync(cancellationToken);

                return ToRead(stream, []);
            }

            await Task.Delay(Options.PollInterval, cancellationToken);
        }
    }

    private async Task<List<OutboundMessage>> TryClaimAsync(
        OutboundStream stream,
        int maxMessages,
        CancellationToken cancellationToken)
    {
        await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        DateTime utcNow = dateTimeProvider.UtcNow;

        List<OutboundMessage> claimed = await dbContext.OutboundMessages
            .FromSqlRaw(ClaimSql, stream.Ispb, utcNow - Options.RedeliveryTimeout, maxMessages)
            .ToListAsync(cancellationToken);

        if (claimed.Count == 0)
        {
            return claimed;
        }

        claimed = claimed.OrderBy(m => m.Sequence).ToList();

        stream.Advance(utcNow);
        foreach (OutboundMessage message in claimed)
        {
            message.Deliver(stream.Id, stream.CurrentToken, utcNow);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return claimed;
    }

    private IQueryable<OutboundMessage> DeliveredWith(OutboundStream stream, string pullToken) =>
        dbContext.OutboundMessages.Where(m =>
            m.StreamId == stream.Id &&
            m.PullToken == pullToken &&
            m.Status == OutboundMessageStatus.Delivered);

    private static StreamRead ToRead(OutboundStream stream, IEnumerable<OutboundMessage> messages) =>
        new(stream.Ispb, stream.CurrentToken, messages.Select(m => new StreamMessage(m.ResourceId.Value, m.Content)).ToList());
}
