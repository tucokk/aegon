using Aegon.Common.Application.Messaging;

namespace Aegon.Modules.Accounts.Application.Customers.ReactivateCustomer;

public sealed record ReactivateCustomerCommand(Guid CustomerId) : ICommand;
