using Aegon.Common.Application.Clock;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.Features.Failures;

// One balance per PSP in the primary channel (Manual das Interfaces de Comunicação 1.12, section 2.2.1.5, p. 17-19):
// a request is refused while the balance is zero or negative, and a refused request costs nothing.
// The cost is charged as the request is received (the manual charges while processing), and may leave the balance negative.
internal sealed class TokenBucket(IOptions<FailureOptions> options, IDateTimeProvider dateTimeProvider)
{
    private readonly Dictionary<string, Balance> _balances = [];
    private readonly Lock _lock = new();

    public bool IsEnabled => Options.Enabled;

    private FailureOptions.TokenBucketOptions Options => options.Value.TokenBucket;

    // Retry-After: whole seconds until the balance is positive again
    public bool TryConsume(string ispb, decimal cost, out TimeSpan retryAfter)
    {
        retryAfter = TimeSpan.Zero;

        if (!IsEnabled)
        {
            return true;
        }

        DateTime utcNow = dateTimeProvider.UtcNow;

        lock (_lock)
        {
            decimal balance = Refill(ispb, utcNow);

            if (balance <= 0m)
            {
                // Strictly positive: a deficit of exactly N refills is still zero after N seconds
                decimal seconds = Math.Floor(-balance / Options.RefillPerSecond) + 1;
                retryAfter = TimeSpan.FromSeconds((double)seconds);

                return false;
            }

            _balances[ispb] = new Balance(balance - cost, utcNow);

            return true;
        }
    }

    private decimal Refill(string ispb, DateTime utcNow)
    {
        if (!_balances.TryGetValue(ispb, out Balance? last))
        {
            return Options.Capacity;
        }

        decimal elapsed = (decimal)Math.Max((utcNow - last.UpdatedAtUtc).TotalSeconds, 0);

        return Math.Min(Options.Capacity, last.Tokens + elapsed * Options.RefillPerSecond);
    }

    private sealed record Balance(decimal Tokens, DateTime UpdatedAtUtc);
}
