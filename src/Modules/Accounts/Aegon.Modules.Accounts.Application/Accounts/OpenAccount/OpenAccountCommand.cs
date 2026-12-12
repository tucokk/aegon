using Aegon.Common.Application.Messaging;

namespace Aegon.Modules.Accounts.Application.Accounts.OpenAccount;

public sealed record OpenAccountCommand(string Document, string Name, string? TradeName)
    : ICommand<OpenAccountResponse>;