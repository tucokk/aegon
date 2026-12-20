namespace Aegon.Modules.Bacen.Features.Streams;

internal sealed class StreamOptions
{
    public const string SectionName = "Bacen:Icom:Stream";

    // The manual only says the API waits "some seconds" (section 2.2.2.7)
    public int WaitTimeoutInMilliseconds { get; init; } = 5000;

    public int PollIntervalInMilliseconds { get; init; } = 250;

    // Manual section 2.2.2.10: "at now limited by 6 per channel participant"
    public int MaxStreamsPerIspb { get; init; } = 6;

    public int IdleTimeoutInSeconds { get; init; } = 60;

    public int RedeliveryTimeoutInSeconds { get; init; } = 60;

    public TimeSpan WaitTimeout => 
        TimeSpan.FromMilliseconds(WaitTimeoutInMilliseconds);

    public TimeSpan PollInterval => 
        TimeSpan.FromMilliseconds(PollIntervalInMilliseconds);

    public TimeSpan IdleTimeout => 
        TimeSpan.FromSeconds(IdleTimeoutInSeconds);

    public TimeSpan RedeliveryTimeout => 
        TimeSpan.FromSeconds(RedeliveryTimeoutInSeconds);
}
