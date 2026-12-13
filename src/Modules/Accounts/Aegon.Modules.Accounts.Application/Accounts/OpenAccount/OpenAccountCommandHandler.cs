using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Abstractions.AccountNumber;
using Aegon.Modules.Accounts.Application.Abstractions.Data;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Aegon.Modules.Accounts.Application.Accounts.OpenAccount;

internal sealed class OpenAccountCommandHandler(
    IDateTimeProvider dateTimeProvider,
    IApplicationDbContext dbContext,
    IAccountNumberSequenceResolver sequenceResolver,
    IUnitOfWork unitOfWork,
    ILogger<OpenAccountCommandHandler> logger) : ICommandHandler<OpenAccountCommand, OpenAccountResponse>
{
    public async Task<Result<OpenAccountResponse>> Handle(
        OpenAccountCommand request,
        CancellationToken cancellationToken)
    {
        Result<Customer> customerResult = await CreateCustomer(
            request.Document,
            request.Name,
            request.TradeName,
            cancellationToken);
        if (customerResult.IsFailure)
        {
            return customerResult.Error;
        }
        
        Customer customer = customerResult.Value;

        Result<Account> accountResult = AccountNumber.Create(await sequenceResolver.ResolveNextAsync(cancellationToken))
            .Map(number => Account.Open(customer.Id, number, dateTimeProvider.UtcNow));
        
        if (accountResult.IsFailure)
        {
            return accountResult.Error;
        }

        Account account = accountResult.Value;

        dbContext.Customers.Add(customer);
        dbContext.Accounts.Add(account);
        
        await unitOfWork.SaveChangesAsync(cancellationToken);
        
        logger.LogInformation(
            "Account opened [customerId: {CustomerId}. accountId: {AccountId}", 
            customer.Id, 
            account.Id);

        return OpenAccountResponse.From(account, customer);
    }

    private async Task<Result<Customer>> CreateCustomer(
        string providedDocument,
        string name,
        string? tradeName,
        CancellationToken cancellationToken)
    {
        if (!Document.Create(providedDocument).TryGetValue(out Document document, out Error documentError))
        {
            return documentError;
        }      
        
        if (await dbContext.Customers.AnyAsync(c => c.Document == document, cancellationToken))
        {
            return CustomerErrors.DocumentAlreadyRegistered(document.Value);
        }

        return Customer.Create(document, name, dateTimeProvider.UtcNow, tradeName);
    }
}