using Aegon.Modules.Accounts.Application.Abstractions.AccountNumber;

namespace Aegon.Modules.Accounts.Infrastructure.AccountNumbers;

/// <summary>
/// TEMPORARY. In-memory counter that starts at 1 on every process start, so it collides with accounts already
/// persisted after a restart. To be replaced by the PostgreSQL sequence implementation.
/// </summary>
internal sealed class TemporaryAccountNumberSequenceResolver : IAccountNumberSequenceResolver
{
    private readonly object _lock = new();
    private long _current;

    public Task<long> ResolveNextAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(++_current);
        }
    }
}
