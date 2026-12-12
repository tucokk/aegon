using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Abstractions.Data;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Movements;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Aegon.Modules.Accounts.Application.Accounts.CreditAccount;

internal sealed class CreditAccountCommandHandler(
    IDateTimeProvider dateTimeProvider,
    IApplicationDbContext dbContext,
    IUnitOfWork unitOfWork,
    ILogger<CreditAccountCommandHandler> logger) : ICommandHandler<CreditAccountCommand, CreditAccountResponse>
{
    public async Task<Result<CreditAccountResponse>> Handle(
        CreditAccountCommand request,
        CancellationToken cancellationToken)
    {
        Result<Agency> agencyResult = Agency.Create(request.Agency);
        Result<AccountNumber> numberResult = AccountNumber.Parse(request.AccountNumber);

        if (agencyResult.IsFailure || numberResult.IsFailure)
        {
            return ValidationError.FromResults([agencyResult, numberResult]);
        }

        if (!Money.Create(request.Amount).TryGetValue(out Money amount, out Error amountError))
        {
            return amountError;
        }

        Agency agency = agencyResult.Value;
        AccountNumber number = numberResult.Value;

        Account? account = await dbContext.Accounts
            .SingleOrDefaultAsync(a => a.Agency == agency && a.Number == number, cancellationToken);

        if (account is null)
        {
            return AccountErrors.NotFound(agency, number);
        }

        Movement? existing = await dbContext.Movements
            .AsNoTracking()
            .SingleOrDefaultAsync(
                m => m.AccountId == account.Id
                     && m.Type == MovementType.Credit
                     && m.Identifier == request.Identifier,
                cancellationToken);

        if (existing is not null)
        {
            return existing.Amount == amount
                ? CreditAccountResponse.From(existing)
                : MovementErrors.IdentifierAlreadyUsed(request.Identifier);
        }

        Result<Movement> movementResult = account.Credit(request.Identifier, amount, dateTimeProvider.UtcNow);
        if (movementResult.IsFailure)
        {
            return movementResult.Error;
        }

        dbContext.Movements.Add(movementResult.Value);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return AccountErrors.ConcurrentUpdate;
        }
        
        logger.LogInformation(
            "Account credited [accountId: {AccountId}, movementId: {MovementId}]",
            account.Id,
            movementResult.Value.Id);

        return CreditAccountResponse.From(movementResult.Value);
    }
}