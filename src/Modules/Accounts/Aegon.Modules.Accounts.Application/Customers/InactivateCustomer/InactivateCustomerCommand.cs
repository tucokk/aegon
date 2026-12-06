using Aegon.Common.Application.Messaging;

namespace Aegon.Modules.Accounts.Application.Customers.InactivateCustomer;

public sealed record InactivateCustomerCommand(Guid CustomerId) : ICommand;
