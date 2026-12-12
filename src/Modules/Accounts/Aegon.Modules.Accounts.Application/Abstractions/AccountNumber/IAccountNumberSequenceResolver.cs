namespace Aegon.Modules.Accounts.Application.Abstractions.AccountNumber;

public interface IAccountNumberSequenceResolver
{
    public Task<long> ResolveNextAsync(CancellationToken cancellationToken = default);
}