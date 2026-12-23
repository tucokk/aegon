using System.Diagnostics;
using Aegon.Common.Application.Clock;
using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.Streams;
using Aegon.Modules.Bacen.Features.Failures;
using Aegon.Modules.Bacen.Icom;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.Features.Streams;

// Manual das Interfaces de Comunicação 1.12, sections 2.2.2.7 and 2.2.2.8.
// Runs inside the handler's transaction, which keeps the stream row locked until the answer is decided.
internal sealed class StreamDelivery(
    BacenDbContext dbContext,
    IDateTimeProvider dateTimeProvider,
    IOptions<StreamOptions> options,
    IOptions<FailureOptions> failureOptions)
{
    public StreamOptions Options => options.Value;

    // Closed or idle stream: 410 (section 2.1.1)
    public async Task<Result<OutboundStream>> OpenStreamWithLockAsync(
        Ispb ispb,
        string pullToken,
        CancellationToken cancellationToken)
    {
        OutboundStream? stream = await dbContext.LockStreamAsync(ispb, pullToken, cancellationToken);
        if (stream is null)
        {
            return IcomErrors.NotFound;
        }

        return stream.IsOpen(dateTimeProvider.UtcNow, Options.IdleTimeout) 
            ? stream 
            : IcomErrors.Gone;
    }

    public async Task AcknowledgeAsync(OutboundStream stream, string pullToken, CancellationToken cancellationToken)
    {
        DateTime utcNow = dateTimeProvider.UtcNow;

        double redeliveryRate = failureOptions.Value.RedeliveryRate;

        foreach (OutboundMessage message in await dbContext.LockDeliveredMessagesAsync(stream.Id, pullToken, cancellationToken))
        {
            bool redeliver = redeliveryRate > 0 && Random.Shared.NextDouble() < redeliveryRate;
            if (!redeliver || !message.ReturnToQueue(utcNow))
            {
                message.MarkAsRead(utcNow);
            }
        }
    }

    // Accept may change between reads: what does not fit goes back to the queue
    public async Task<StreamRead> RedeliverAsync(OutboundStream stream, int maxMessages, CancellationToken cancellationToken)
    {
        DateTime utcNow = dateTimeProvider.UtcNow;

        List<OutboundMessage> delivered = await dbContext.LockDeliveredMessagesAsync(
            stream.Id, 
            stream.CurrentToken,
            cancellationToken);

        // Nothing to deliver again: the read waits for new messages, as any other (section 2.2.2.7)
        if (delivered.Count == 0)
        {
            return await ReadAsync(stream, maxMessages, cancellationToken);
        }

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

        List<OutboundMessage> claimed = await dbContext.ClaimMessagesAsync(
            stream.Ispb,
            utcNow - Options.RedeliveryTimeout,
            maxMessages,
            cancellationToken);

        if (claimed.Count == 0)
        {
            return claimed;
        }

        stream.Advance(utcNow);
        foreach (OutboundMessage message in claimed)
        {
            message.Deliver(stream.Id, stream.CurrentToken, utcNow);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return claimed;
    }

    private static StreamRead ToRead(OutboundStream stream, IEnumerable<OutboundMessage> messages) =>
        new(stream.Ispb.Value, stream.CurrentToken, messages.Select(m => 
            new StreamMessage(m.ResourceId.Value, m.Content)).ToList());
}
