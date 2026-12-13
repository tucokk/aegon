using Aegon.Common.Application.Messaging;

namespace Aegon.Modules.Accounts.Application.Accounts.UnblockAccount;

public sealed record UnblockAccountCommand(string Agency, string AccountNumber) 
    : ICommand<UnblockAccountResponse>;