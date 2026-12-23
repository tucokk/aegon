namespace Aegon.Modules.Bacen.Features.Failures;

// Failures of the BCB, all off at first and turned on in modules.bacen.json (docs/decisions/bacen-simulation.md)
internal sealed class FailureOptions
{
    public const string SectionName = "Bacen:Failures";

    // Delay added to every ICOM request; 0 turns it off
    public int LatencyInMilliseconds { get; init; }

    // Chance, from 0 to 1, of an ICOM request getting 503 without being processed
    public double UnavailableRate { get; init; }

    public TokenBucketOptions TokenBucket { get; init; } = new();

    // Chance, from 0 to 1, of a confirmed message going out again with the same PI-ResourceId
    public double RedeliveryRate { get; init; }

    // From t0' to t4 (Manual de Tempos 7.0, section 1.1); 0 turns it off
    public int SettlementTimeoutInSeconds { get; init; }

    public TimeSpan Latency => TimeSpan.FromMilliseconds(LatencyInMilliseconds);
    public TimeSpan SettlementTimeout => TimeSpan.FromSeconds(SettlementTimeoutInSeconds);
    public bool IsSettlementTimeoutEnabled => SettlementTimeoutInSeconds > 0;

    internal sealed class TokenBucketOptions
    {
        // Primary channel (Manual das Interfaces de Comunicação 1.12, section 2.2.1.5)
        public bool Enabled { get; init; }
        public decimal Capacity { get; init; } = 3750m;
        public decimal RefillPerSecond { get; init; } = 750m;
    }
}
