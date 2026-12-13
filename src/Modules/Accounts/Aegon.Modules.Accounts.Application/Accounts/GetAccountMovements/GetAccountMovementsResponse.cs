namespace Aegon.Modules.Accounts.Application.Accounts.GetAccountMovements;

public sealed record GetAccountMovementsResponse(IReadOnlyList<MovementItem> Movements);