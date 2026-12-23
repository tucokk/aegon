using System.Globalization;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.PiAccounts;
using Aegon.Modules.Bacen.Domain.Streams;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Bacen.Database;

public sealed partial class BacenDbContext
{
    public async Task<List<PiAccount>> LockPiAccountsAsync(
        Ispb[] ispbs, 
        CancellationToken cancellationToken = default)
    {
        return await PiAccounts
            .FromSqlRaw(LockPiAccountsSql, (object)ispbs.Select(i => i.Value).Distinct().ToArray())
            .ToListAsync(cancellationToken);
    }

    public Task LockIspbAsync(Ispb ispb, CancellationToken cancellationToken = default) =>
        Database.ExecuteSqlRawAsync(
            LockIspbSql, 
            [int.Parse(ispb.Value, CultureInfo.InvariantCulture)], 
            cancellationToken);

    public async Task<OutboundStream?> LockStreamAsync(
        Ispb ispb, 
        string pullToken,
        CancellationToken cancellationToken = default)
    {
        List<OutboundStream> streams = await OutboundStreams
            .FromSqlRaw(LockStreamSql, ispb.Value, pullToken)
            .ToListAsync(cancellationToken);

        return streams.SingleOrDefault();
    }

    public async Task<List<OutboundMessage>> LockDeliveredMessagesAsync(
        Guid streamId,
        string pullToken,
        CancellationToken cancellationToken = default)
    {
        List<OutboundMessage> delivered = await OutboundMessages
            .FromSqlRaw(LockDeliveredSql, streamId, pullToken)
            .ToListAsync(cancellationToken);

        return delivered.OrderBy(m => m.Sequence).ToList();
    }

    public async Task<List<OutboundMessage>> ClaimMessagesAsync(
        Ispb ispb,
        DateTime redeliverDeliveredBeforeUtc,
        int maxMessages,
        CancellationToken cancellationToken = default)
    {
        List<OutboundMessage> claimed = await OutboundMessages
            .FromSqlRaw(ClaimSql, ispb.Value, redeliverDeliveredBeforeUtc, maxMessages)
            .ToListAsync(cancellationToken);

        return claimed.OrderBy(m => m.Sequence).ToList();
    }

    private const string Delivered = nameof(OutboundMessageStatus.Delivered);

    // Always in ISPB order, so two payments between the same participants in opposite directions cannot deadlock
    private static readonly string LockPiAccountsSql = $$"""
        SELECT
            *
        FROM {{Schemas.Bacen}}.pi_accounts
        WHERE 1=1
            AND ispb = ANY({0})
        ORDER BY ispb
        FOR UPDATE
        """;

    private const string LockIspbSql = """
        SELECT 
            pg_advisory_xact_lock(4101, {0})
        """;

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
}
