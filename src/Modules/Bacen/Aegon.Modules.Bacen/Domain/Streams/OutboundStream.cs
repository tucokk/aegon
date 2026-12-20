using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Domain.Streams;

public sealed class OutboundStream : Entity
{
    public const int MaxMessagesPerRead = 10;

    private OutboundStream()
    {
    }

    public Guid Id { get; private init; }

    public string Ispb { get; private init; } = null!;

    public string CurrentToken { get; private set; } = null!;

    public string? PreviousToken { get; private set; }

    public OutboundStreamStatus Status { get; private set; }

    public DateTime CreatedAtUtc { get; private init; }

    public DateTime LastActivityAtUtc { get; private set; }

    public static OutboundStream Open(string ispb, DateTime utcNow) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            Ispb = ispb,
            CurrentToken = PullToken.New(),
            Status = OutboundStreamStatus.Open,
            CreatedAtUtc = utcNow,
            LastActivityAtUtc = utcNow
        };

    public bool IsOpen(DateTime utcNow, TimeSpan idleTimeout) =>
        Status == OutboundStreamStatus.Open && LastActivityAtUtc.Add(idleTimeout) >= utcNow;

    public void Touch(DateTime utcNow) => 
        LastActivityAtUtc = utcNow;

    public void Advance(DateTime utcNow)
    {
        PreviousToken = CurrentToken;
        CurrentToken = PullToken.New();
        LastActivityAtUtc = utcNow;
    }

    public void Close(DateTime utcNow)
    {
        Status = OutboundStreamStatus.Closed;
        LastActivityAtUtc = utcNow;
    }
}
