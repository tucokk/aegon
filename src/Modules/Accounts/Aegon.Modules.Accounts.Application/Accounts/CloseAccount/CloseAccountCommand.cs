using Aegon.Common.Application.Messaging;

namespace Aegon.Modules.Accounts.Application.Accounts.CloseAccount;

public sealed record CloseAccountCommand(string Agency, string AccountNumber)
    : ICommand<CloseAccountResponse>;