using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Abstractions.Data;
using Aegon.Modules.Accounts.Domain.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Aegon.Modules.Accounts.Application.Customers.ReactivateCustomer;

internal sealed class ReactivateCustomerCommandHandler(
    IApplicationDbContext dbContext,
    ILogger<ReactivateCustomerCommandHandler> logger,
    IDateTimeProvider dateTimeProvider,
    IUnitOfWork unitOfWork) : ICommandHandler<ReactivateCustomerCommand>
{
    public async Task<Result> Handle(
        ReactivateCustomerCommand request,
        CancellationToken cancellationToken)
    {
        Customer? customer = await dbContext.Customers
            .FirstOrDefaultAsync(c => c.Id == request.CustomerId, cancellationToken);

        if (customer is null)
        {
            return CustomerErrors.NotFound(request.CustomerId);
        }

        Result result = customer.Reactivate(dateTimeProvider.UtcNow);
        if (result.IsFailure)
        {
            return result;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Customer reactivated: {CustomerId}", customer.Id);

        return Result.Success();
    }
}
