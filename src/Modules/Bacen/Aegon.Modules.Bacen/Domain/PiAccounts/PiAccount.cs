using Aegon.Common.Domain;

namespace Aegon.Modules.Bacen.Domain.PiAccounts;

public sealed class PiAccount : Entity
{
    private PiAccount()
    {
    }

    public Guid Id { get; private init; }
    public Ispb Ispb { get; private init; } = null!;
    public decimal Balance { get; private set; }
    public decimal BlockedAmount { get; private set; }
    public PiAccountStatus Status { get; private init; }
    public DateTime OpenedAtUtc { get; private init; }

    public decimal AvailableBalance => Balance - BlockedAmount;
    public bool IsActive => Status == PiAccountStatus.Active;

    public static PiAccount Open(Ispb ispb, decimal initialBalance, bool active, DateTime utcNow) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            Ispb = ispb,
            Balance = initialBalance,
            Status = active ? PiAccountStatus.Active : PiAccountStatus.Inactive,
            OpenedAtUtc = utcNow
        };

    public Result Deposit(decimal amount)
    {
        if (amount <= 0)
        {
            return PiAccountErrors.AmountMustBePositive;
        }

        Balance += amount;

        return Result.Success();
    }

    public Result Block(decimal amount)
    {
        if (AvailableBalance < amount)
        {
            return PiAccountErrors.InsufficientFunds;
        }

        BlockedAmount += amount;

        return Result.Success();
    }

    public void Release(decimal amount) => 
        BlockedAmount -= amount;

    public void Debit(decimal blockedAmount)
    {
        BlockedAmount -= blockedAmount;
        Balance -= blockedAmount;
    }

    public void Credit(decimal amount) => 
        Balance += amount;
}
