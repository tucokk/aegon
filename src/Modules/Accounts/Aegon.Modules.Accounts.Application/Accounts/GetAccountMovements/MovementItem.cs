using Aegon.Modules.Accounts.Domain.Movements;

namespace Aegon.Modules.Accounts.Application.Accounts.GetAccountMovements;

public sealed record MovementItem(
    Guid MovementId,
    string Type,
    decimal Amount,
    string Identifier,
    DateTime OccurredAtUtc,
    decimal BalanceAfter)
{
    public static MovementItem From(Movement movement)
    {
        return new(
            movement.Id,
            movement.Type.ToString(),
            movement.Amount.Amount,
            movement.Identifier,
            movement.OccurredAtUtc,
            movement.BalanceAfter.Amount);
    }
}