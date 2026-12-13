using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Movements;

namespace Aegon.Modules.Accounts.Domain.Accounts;

public sealed class Account : Entity
{
    private Account()
    {
    }
    
    public Guid Id { get; private init; }
    public Guid CustomerId { get; private init; }
    public Agency Agency { get; private init; } = null!;
    public AccountNumber Number { get; private init; } = null!;
    public AccountType Type { get; private init; }
    public AccountStatus Status { get; private set; }
    public DateTime OpenedAtUtc { get; private init; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public Money Balance { get; private set; } = null!;
    public Money ReservedAmount { get; private set; } = null!;
    
    // RN-08: the balance minus the amounts reserved by operations that have not finished yet.
    public Money AvailableBalance => Balance - ReservedAmount;

    public static Account Open(Guid customerId, AccountNumber number, DateTime utcNow)
    {
        Account account = new()
        {
            Id = Guid.CreateVersion7(),
            CustomerId = customerId,
            Agency = Agency.Default,
            Number = number,
            Type = AccountType.Payment,
            Status = AccountStatus.Active,
            OpenedAtUtc = utcNow,
            Balance = Money.Zero,
            ReservedAmount = Money.Zero
        };
        
        return account;
    }
    
    public Result Block(DateTime utcNow)
    {        
        if (Status.IsClosed)
        {
            return AccountErrors.AlreadyClosed;
        }
        
        if (Status.IsBlocked)
        {
            return AccountErrors.AlreadyBlocked;
        }
        
        Status = AccountStatus.Blocked;
        UpdatedAtUtc = utcNow;

        return Result.Success();
    }

    public Result Unblock(DateTime utcNow)
    {
        if (Status.IsClosed)
        {
            return AccountErrors.AlreadyClosed;
        }
        
        if (!Status.IsBlocked)
        {
            return AccountErrors.NotBlocked;
        }

        Status = AccountStatus.Active;
        UpdatedAtUtc = utcNow;

        return Result.Success();
    }

    public Result Close(DateTime utcNow)
    {
        if (Status.IsClosed)
        {
            return AccountErrors.AlreadyClosed;
        }

        if (!Balance.IsZero)
        {
            return AccountErrors.HasBalance;
        }
        
        Status = AccountStatus.Closed;
        UpdatedAtUtc = utcNow;
        
        return Result.Success();
    }

    public Result<Movement> Credit(string identifier, Money amount, DateTime utcNow)
    {
        if (Status.IsBlocked)
        {
            return AccountErrors.Blocked;
        }

        if (Status.IsClosed)
        {
            return AccountErrors.Closed;
        }
        
        Error? validationError = ValidateCredit(identifier, amount);
        if (validationError is not null)
        {
            return validationError;
        }

        Balance += amount;

        return Movement.Credit(Id, identifier, amount, Balance, utcNow);
    }

    private static Error? ValidateCredit(string identifier, Money amount)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            return MovementErrors.IdentifierRequired;
        }

        if (identifier.Length > Movement.MaxIdentifierLength)
        {
            return MovementErrors.IdentifierTooLong(Movement.MaxIdentifierLength);
        }

        if (amount.IsZero)
        {
            return MoneyErrors.MustBePositive;
        }

        return null;
    }
}