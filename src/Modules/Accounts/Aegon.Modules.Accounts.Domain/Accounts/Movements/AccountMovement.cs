using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Accounts.Movements.Events;
using Aegon.Modules.Accounts.Domain.Common;

namespace Aegon.Modules.Accounts.Domain.Accounts.Movements;

public sealed class AccountMovement : Entity
{
    private AccountMovement()
    {
    }

    public Guid Id { get; private init; }
    public Guid AccountId { get; private init; }
    public AccountMovementType Type { get; private init; }
    public Money Amount { get; private init; }
    public Money BalanceAfter { get; private init; }
    public ReconciliationIdentifier ReconciliationIdentifier { get; private init; }
    public DateTime OccurredAtUtc { get; private init; }

    internal static Result<AccountMovement> Create(
        Guid accountId,
        AccountMovementType type,
        Money amount,
        Money balanceAfter,
        ReconciliationIdentifier reconciliationIdentifier,
        DateTime utcNow)
    {
        if (amount.Amount == 0)
        {
            return AccountMovementErrors.NonPositiveAmount;
        }

        AccountMovement accountMovement = new()
        {
            Id = Guid.CreateVersion7(),
            AccountId = accountId,
            Type = type,
            Amount = amount,
            BalanceAfter = balanceAfter,
            ReconciliationIdentifier = reconciliationIdentifier,
            OccurredAtUtc = utcNow
        };
        
        accountMovement.Raise(new AccountMovementCreatedDomainEvent(accountMovement.Id));

        return accountMovement;
    }
}
