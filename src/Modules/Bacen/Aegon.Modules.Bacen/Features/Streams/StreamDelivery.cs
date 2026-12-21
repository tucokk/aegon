using System.Diagnostics;
using Aegon.Common.Application.Clock;
using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.Streams;
using Aegon.Modules.Bacen.Icom;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.Features.Streams;

// Manual das Interfaces de Comunicação 1.12, sections 2.2.2.7 and 2.2.2.8.
// Runs inside the handler's transaction, which keeps the stream row locked until the answer is decided.
internal sealed class StreamDelivery(
    BacenDbContext dbContext,
    IDateTimeProvider dateTimeProvider,
    IOptions<StreamOptions> options)
{
    private const string Delivered = nameof(OutboundMessageStatus.Delivered);

    private static readonly string LockStreamSql = $$"""
        SELECT 
            *
        FROM {{Schemas.Bacen}}.outbound_streams
        WHERE 1=1
            AND ispb = {0}
            AND (
                current_token = {1}
                OR previous_token = {1}
            )
        FOR UPDATE
        """;

    private static readonly string LockDeliveredSql = $$"""
        SELECT 
            *
        FROM {{Schemas.Bacen}}.outbound_messages
        WHERE 1=1
            AND stream_id = {0}
            AND pull_token = {1}
            AND status = '{{Delivered}}'
        ORDER BY sequence
        FOR UPDATE
        """;

    // Unconfirmed messages come back after the redelivery timeout
    private static readonly string ClaimSql = $$"""
        SELECT 
            *
        FROM {{Schemas.Bacen}}.outbound_messages
        WHERE 1=1
            AND ispb = {0}
            AND (
                status = '{{nameof(OutboundMessageStatus.Pending)}}'
                OR (status = '{{Delivered}}' AND delivered_at_utc < {1})
            )
        ORDER BY sequence
        LIMIT {2}
        FOR UPDATE SKIP LOCKED
        """;

    private const string LockIspbSql = """
        SELECT 
            pg_advisory_xact_lock(4101, {0})
        """;

    public StreamOptions Options => options.Value;

    public Task LockIspbAsync(Ispb ispb, CancellationToken cancellationToken) =>
        dbContext.Database.ExecuteSqlRawAsync(LockIspbSql, [int.Parse(ispb.Value, System.Globalization.CultureInfo.InvariantCulture)], cancellationToken);

    // Closed or idle stream: 410 (section 2.1.1)
    public async Task<Result<OutboundStream>> OpenStreamWithLockAsync(
        Ispb ispb,
        string pullToken,
        CancellationToken cancellationToken)
    {
        List<OutboundStream> streams = await dbContext.OutboundStreams
            .FromSqlRaw(LockStreamSql, ispb.Value, pullToken)
            .ToListAsync(cancellationToken);

        OutboundStream? stream = streams.SingleOrDefault();
        if (stream is null)
        {
            return IcomErrors.NotFound;
        }

        return stream.IsOpen(dateTimeProvider.UtcNow, Options.IdleTimeout) ? stream : IcomErrors.Gone;
    }

    public async Task AcknowledgeAsync(OutboundStream stream, string pullToken, CancellationToken cancellationToken)
    {
        DateTime utcNow = dateTimeProvider.UtcNow;

        foreach (OutboundMessage message in await LockDeliveredAsync(stream, pullToken, cancellationToken))
        {
            message.MarkAsRead(utcNow);
        }
    }

    // Accept may change between reads: what does not fit goes back to the queue
    public async Task<StreamRead> RedeliverAsync(OutboundStream stream, int maxMessages, CancellationToken cancellationToken)
    {
        DateTime utcNow = dateTimeProvider.UtcNow;

        List<OutboundMessage> delivered = await LockDeliveredAsync(stream, stream.CurrentToken, cancellationToken);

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
        DateTime utcNow = dateTimeProvider.UtcNow;

        List<OutboundMessage> claimed = await dbContext.OutboundMessages
            .FromSqlRaw(ClaimSql, stream.Ispb.Value, utcNow - Options.RedeliveryTimeout, maxMessages)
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

        return claimed;
    }

    private async Task<List<OutboundMessage>> LockDeliveredAsync(
        OutboundStream stream,
        string pullToken,
        CancellationToken cancellationToken)
    {
        List<OutboundMessage> delivered = await dbContext.OutboundMessages
            .FromSqlRaw(LockDeliveredSql, stream.Id, pullToken)
            .ToListAsync(cancellationToken);

        return delivered.OrderBy(m => m.Sequence).ToList();
    }

    private static StreamRead ToRead(OutboundStream stream, IEnumerable<OutboundMessage> messages) =>
        new(stream.Ispb.Value, stream.CurrentToken, messages.Select(m => new StreamMessage(m.ResourceId.Value, m.Content)).ToList());
}
