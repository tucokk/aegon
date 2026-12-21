using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.PiAccounts;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Bacen.Features.PiAccounts;

internal static class PiAccountLocks
{
    // Always in ISPB order, so two payments between the same participants in opposite directions cannot deadlock
    private static readonly string LockSql = $$"""
        SELECT
            *
        FROM {{Schemas.Bacen}}.pi_accounts
        WHERE 1=1
            AND ispb = ANY({0})
        ORDER BY ispb
        FOR UPDATE
        """;

    public static Task<List<PiAccount>> LockPiAccountsAsync(
        this BacenDbContext dbContext,
        Ispb[] ispbs,
        CancellationToken cancellationToken) =>
        dbContext.PiAccounts
            .FromSqlRaw(LockSql, (object)ispbs.Select(i => i.Value).Distinct().ToArray())
            .ToListAsync(cancellationToken);
}
