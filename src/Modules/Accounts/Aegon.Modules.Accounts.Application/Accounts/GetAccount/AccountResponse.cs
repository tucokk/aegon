namespace Aegon.Modules.Accounts.Application.Accounts.GetAccount;

public sealed record AccountResponse(
    Guid Id,
    Guid CustomerId,
    AccountNumberResponse AccountNumber,
    string Agency,
    string Type,
    string Status,
    DateTime OpenedAtUtc);