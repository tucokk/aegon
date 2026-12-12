using Aegon.Modules.Accounts.Domain.Movements;

namespace Aegon.Modules.Accounts.Application.Accounts.CreditAccount;

public sealed record CreditAccountResponse(
    Guid MovementId,
    string Identifier,
    decimal Amount,
    DateTime OccurredAtUtc,
    decimal BalanceAfter)
{
    public static CreditAccountResponse From(Movement movement) => new(
        movement.Id,
        movement.Identifier,
        movement.Amount.Amount,
        movement.OccurredAtUtc,
        movement.BalanceAfter.Amount);
}