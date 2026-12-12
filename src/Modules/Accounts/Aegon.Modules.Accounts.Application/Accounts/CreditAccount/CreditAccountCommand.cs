using Aegon.Common.Application.Messaging;

namespace Aegon.Modules.Accounts.Application.Accounts.CreditAccount;

public sealed record CreditAccountCommand(
    string Agency,
    string AccountNumber,
    string Identifier,
    decimal Amount) : ICommand<CreditAccountResponse>;