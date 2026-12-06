using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Abstractions.Data;
using Aegon.Modules.Accounts.Domain.Accounts;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.Application.Accounts.GetAccount;

internal sealed class GetAccountQueryHandler(IApplicationDbContext dbContext)
    : IQueryHandler<GetAccountQuery, AccountResponse>
{
    public async Task<Result<AccountResponse>> Handle(GetAccountQuery request, CancellationToken cancellationToken)
    {
        AccountResponse? accountResponse = await dbContext.Accounts
            .AsNoTracking()
            .Where(account => account.Id == request.AccountId)
            .Select(account => new AccountResponse(
                account.Id,
                account.CustomerId,
                AccountNumberResponse.From(account.AccountNumber),
                account.Agency.Value,
                account.Type.ToString(),
                account.Status.ToString(),
                account.OpenedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        if (accountResponse is null)
        {
            return AccountErrors.NotFound(request.AccountId);
        }
        
        return accountResponse;
    }
}
