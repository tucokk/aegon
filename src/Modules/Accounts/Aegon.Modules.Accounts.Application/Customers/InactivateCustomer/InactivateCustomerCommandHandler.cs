using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Abstractions.Data;
using Aegon.Modules.Accounts.Domain.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Aegon.Modules.Accounts.Application.Customers.InactivateCustomer;

internal sealed class InactivateCustomerCommandHandler(
    IApplicationDbContext dbContext,
    ILogger<InactivateCustomerCommandHandler> logger,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork) : ICommandHandler<InactivateCustomerCommand>
{
    public async Task<Result> Handle(
        InactivateCustomerCommand request,
        CancellationToken cancellationToken)
    {
        Customer? customer = await dbContext.Customers
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId, cancellationToken);

        if (customer is null)
        {
            return CustomerErrors.NotFound(request.CustomerId);
        }

        Result result = customer.Inactivate(dateTimeProvider.UtcNow);
        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Customer inactivated: {CustomerId}", customer.Id);

        return Result.Success();
    }
}
