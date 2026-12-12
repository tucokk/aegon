using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Common;

namespace Aegon.Modules.Accounts.Domain.Movements;

public sealed class Movement : Entity
{
    public const int MaxIdentifierLength = 35;
    
    private Movement()
    {
    }
    
    public Guid Id { get; private init; }
    public Guid AccountId { get; private init; }
    public MovementType Type { get; private init; }
    public string Identifier { get; private init; } = null!;
    public Money Amount { get; private init; } = null!;
    public Money BalanceAfter { get; private init; } = null!;
    public DateTime OccurredAtUtc { get; private init; }

    internal static Movement Credit(
        Guid accountId,
        string identifier,
        Money amount,
        Money balanceAfter,
        DateTime utcNow)
    {
        return new()
        {
            Id = Guid.CreateVersion7(),
            AccountId = accountId,
            Type = MovementType.Credit,
            Identifier = identifier,
            Amount = amount,
            BalanceAfter = balanceAfter,
            OccurredAtUtc = utcNow
        };
    }
}