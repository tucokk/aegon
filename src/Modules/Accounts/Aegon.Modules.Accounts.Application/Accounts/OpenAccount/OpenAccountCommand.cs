using Aegon.Common.Application.Messaging;

namespace Aegon.Modules.Accounts.Application.Accounts.OpenAccount;

public sealed record OpenAccountCommand(Guid CustomerId) : ICommand<OpenAccountCommandResponse>;