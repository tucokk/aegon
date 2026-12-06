using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Abstractions.Data;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Aegon.Modules.Accounts.Application.Customers.RegisterCustomer;

internal sealed class RegisterCustomerCommandHandler(
    IApplicationDbContext dbContext,
    ILogger<RegisterCustomerCommandHandler> logger,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork) : ICommandHandler<RegisterCustomerCommand, RegisterCustomerCommandResponse>
{
    public async Task<Result<RegisterCustomerCommandResponse>> Handle(
        RegisterCustomerCommand request, 
        CancellationToken cancellationToken)
    {
        if (!Document.Create(request.Document)
            .TryGetValue(out Document document, out Error documentError))
        {
            return documentError;
        }
        
        if (await dbContext.Customers.AnyAsync(c => c.Document == document, cancellationToken))
        {
            return CustomerErrors.AlreadyRegistered;
        }

        Result<Customer> customerResult = Address.Create(
                request.Address.PostalCode,
                request.Address.State,
                request.Address.City,
                request.Address.Street)
            .Bind(address => Customer.Create(
                request.Name,
                request.TradingName,
                document,
                address,
                dateTimeProvider.UtcNow));

        if (!customerResult.TryGetValue(out Customer customer, out Error customerError))
        {
            return customerError;
        }

        dbContext.Customers.Add(customer);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        
        logger.LogInformation("Customer registered: {CustomerId}", customer.Id);

        return RegisterCustomerCommandResponse.From(customer);
    }
}