using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Abstractions.AccountNumbers;
using Aegon.Modules.Accounts.Application.Abstractions.Data;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Aegon.Modules.Accounts.Application.Accounts.OpenAccount;

internal sealed class OpenAccountCommandHandler(
    IApplicationDbContext dbContext,
    IUnitOfWork unitOfWork,
    ILogger<OpenAccountCommandHandler> logger,
    IAccountNumberSequenceResolver accountNumberSequenceResolver,
    IDateTimeProvider dateTimeProvider) : ICommandHandler<OpenAccountCommand, OpenAccountCommandResponse>
{
    public async Task<Result<OpenAccountCommandResponse>> Handle(
        OpenAccountCommand request, 
        CancellationToken cancellationToken)
    {
        Customer? customer = await dbContext.Customers
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId, cancellationToken);
        
        if (customer is null)
        {
            return CustomerErrors.NotFound(request.CustomerId);
        }

        Account? existingAccount = await dbContext.Accounts
            .AsNoTracking()
            .Where(a => a.CustomerId == customer.Id && a.Type == AccountType.Payment)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingAccount is not null)
        {
            return AccountErrors.AlreadyExists(customer.Id);
        }

        long sequence = await accountNumberSequenceResolver.ResolveNextAsync(cancellationToken);
        Result<Account> accountResult = AccountNumber.Create(sequence)
            .Bind(accountNumber => Account.Open(
                customer,
                accountNumber,
                dateTimeProvider.UtcNow));

        if (!accountResult.TryGetValue(out Account account, out Error error))
        {
            return error;
        }

        dbContext.Accounts.Add(account);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        
        logger.LogInformation("Account opened: {AccountId}", account.Id);

        return OpenAccountCommandResponse.From(account);
    }
}