using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Common;

namespace Aegon.Modules.Accounts.Domain.Accounts;

public sealed class Account : Entity
{
    private Account()
    {
    }
    
    public Guid Id { get; private init; }
    public Guid CustomerId { get; private init; }
    public Agency Agency { get; private init; } 
    public AccountNumber Number { get; private init; }
    public AccountType Type { get; private init; }
    public AccountStatus Status { get; private set; }
    public DateTime OpenedAtUtc { get; private init; }
    public Money Balance { get; private set; }
    public Money ReservedAmount { get; private set; }
    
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
}