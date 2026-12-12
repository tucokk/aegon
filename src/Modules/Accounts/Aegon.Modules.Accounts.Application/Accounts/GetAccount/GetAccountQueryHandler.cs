using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Abstractions.Data;
using Aegon.Modules.Accounts.Domain.Accounts;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.Application.Accounts.GetAccount;

internal sealed class GetAccountQueryHandler(IApplicationDbContext dbContext)
    : IQueryHandler<GetAccountQuery, GetAccountResponse>
{
    public async Task<Result<GetAccountResponse>> Handle(
        GetAccountQuery request, 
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

        var row = await (
                from account in dbContext.Accounts.AsNoTracking()
                join customer in dbContext.Customers.AsNoTracking() on account.CustomerId equals customer.Id
                where account.Agency == agency && account.Number == number
                select new { account, customer })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return AccountErrors.NotFound(agency, number);
        }

        return GetAccountResponse.From(row.account, row.customer);
    }
}