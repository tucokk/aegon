using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Abstractions.Data;
using Aegon.Modules.Accounts.Application.Accounts.GetAccount;
using Aegon.Modules.Accounts.Domain.Accounts;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.Application.Accounts.FindAccount;

internal sealed class FindAccountQueryHandler(IApplicationDbContext dbContext)
    : IQueryHandler<FindAccountQuery, AccountResponse>
{
    public async Task<Result<AccountResponse>> Handle(FindAccountQuery request, CancellationToken cancellationToken)
    {
        Result<Agency> agencyResult = Agency.Create(request.Agency);
        if (!agencyResult.TryGetValue(out Agency agency, out Error error))
        {
            return error;
        }

        Result<AccountNumber> accountNumberResult = AccountNumber.Parse(request.AccountNumber, request.Digit);
        if (!accountNumberResult.TryGetValue(out AccountNumber accountNumber, out error))
        {
            return error;
        }

        AccountResponse? accountResponse = await dbContext.Accounts
            .Where(account => account.Agency == agency && account.AccountNumber == accountNumber)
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
            return AccountErrors.NotFound(agency, accountNumber);
        }

        return accountResponse;
    }
}
