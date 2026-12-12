using Aegon.Modules.Accounts.Application.Abstractions.AccountNumber;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.Infrastructure.Accounts;

internal sealed class PostgresAccountNumberSequenceResolver(AccountsDbContext dbContext) 
    : IAccountNumberSequenceResolver
{
    public async Task<long> ResolveNextAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Database.SqlQueryRaw<long>(
                $"SELECT nextval('{Schemas.Accounts}.{AccountsDbContext.AccountNumberSequence}') AS \"Value\"")
            .SingleAsync(cancellationToken);
}