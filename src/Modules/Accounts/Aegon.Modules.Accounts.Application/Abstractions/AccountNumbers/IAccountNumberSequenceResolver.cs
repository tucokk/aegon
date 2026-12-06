namespace Aegon.Modules.Accounts.Application.Abstractions.AccountNumbers;

public interface IAccountNumberSequenceResolver
{
    public Task<long> ResolveNextAsync(CancellationToken cancellationToken);
}