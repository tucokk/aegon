using Aegon.Common.Domain;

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
            OpenedAtUtc = utcNow
        };
        
        return account;
    }
}