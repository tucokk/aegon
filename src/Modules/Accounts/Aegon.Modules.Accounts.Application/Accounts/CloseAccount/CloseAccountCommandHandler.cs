using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Abstractions.Data;
using Aegon.Modules.Accounts.Domain.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Aegon.Modules.Accounts.Application.Accounts.CloseAccount;

internal sealed class CloseAccountCommandHandler(
    IDateTimeProvider dateTimeProvider,
    IApplicationDbContext dbContext,
    IUnitOfWork unitOfWork,
    ILogger<CloseAccountCommandHandler> logger) : ICommandHandler<CloseAccountCommand, CloseAccountResponse>
{
    public async Task<Result<CloseAccountResponse>> Handle(
        CloseAccountCommand request, 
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

        Account? account = await dbContext.Accounts
            .SingleOrDefaultAsync(a => a.Agency == agency && a.Number == number, cancellationToken);
        
        if (account is null)
        {
            return AccountErrors.NotFound(agency, number);
        }

        Result result = account.Close(dateTimeProvider.UtcNow);
        if (result.IsFailure)
        {
            return result.Error;
        }
        
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return AccountErrors.ConcurrentUpdate;
        }

        logger.LogInformation("Account closed [accountId: {AccountId}]", account.Id);

        return CloseAccountResponse.From(account);
    }
}