using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Abstractions.Data;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Movements;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.Application.Accounts.GetAccountMovements;

internal sealed class GetAccountMovementsQueryHandler(
    IDateTimeProvider dateTimeProvider,
    IApplicationDbContext dbContext) : IQueryHandler<GetAccountMovementsQuery, GetAccountMovementsResponse>
{
    private static readonly TimeSpan Window = TimeSpan.FromDays(30);
    
    public async Task<Result<GetAccountMovementsResponse>> Handle(
        GetAccountMovementsQuery request, 
        CancellationToken cancellationToken)
    {
        Result<Agency> agencyResult = Agency.Create(request.Agency);
        Result<AccountNumber> numberResult = AccountNumber.Parse(request.AccountNumber);

        if (agencyResult.IsFailure || numberResult.IsFailure)
        {
            return ValidationError.FromResults([agencyResult, numberResult]);
        }

        Agency agency = agencyResult.Value;
        AccountNumber number = numberResult.Value;

        Guid? accountId = await dbContext.Accounts
            .AsNoTracking()
            .Where(a => a.Agency == agency && a.Number == number)
            .Select(a => (Guid?)a.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (accountId is null)
        {
            return AccountErrors.NotFound(agency, number);
        }

        DateTime since = dateTimeProvider.UtcNow - Window;

        List<Movement> movements = await dbContext.Movements
            .AsNoTracking()
            .Where(m => m.AccountId == accountId && m.OccurredAtUtc >= since)
            .OrderByDescending(m => m.OccurredAtUtc)
            .ThenByDescending(m => m.Id)
            .ToListAsync(cancellationToken);

        return new GetAccountMovementsResponse([.. movements.Select(MovementItem.From)]);
    }
}