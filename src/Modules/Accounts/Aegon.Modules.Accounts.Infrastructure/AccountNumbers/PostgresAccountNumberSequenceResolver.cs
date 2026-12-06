using Aegon.Modules.Accounts.Application.Abstractions.AccountNumbers;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.Infrastructure.AccountNumbers;

internal sealed class PostgresAccountNumberSequenceResolver(AccountsDbContext dbContext)
    : IAccountNumberSequenceResolver
{
    private const string Sql = $"SELECT nextval('{AccountsDbContext.AccountNumberSequence}') AS \"Value\"";

    public async Task<long> ResolveNextAsync(CancellationToken cancellationToken)
    {
        return await dbContext.Database
            .SqlQueryRaw<long>(Sql)
            .SingleAsync(cancellationToken);
    }
}
