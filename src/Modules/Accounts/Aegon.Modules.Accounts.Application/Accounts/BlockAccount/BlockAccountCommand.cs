using Aegon.Common.Application.Messaging;

namespace Aegon.Modules.Accounts.Application.Accounts.BlockAccount;

public sealed record BlockAccountCommand(string Agency, string AccountNumber) 
    : ICommand<BlockAccountResponse>;