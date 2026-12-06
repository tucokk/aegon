namespace Aegon.Modules.Accounts.Domain.Accounts.Movements;

public enum AccountMovementType
{
    Credit,
    Debit
}

public static class AccountMovementTypeExtensions
{
    extension(AccountMovementType type)
    {
        public bool IsCredit => type == AccountMovementType.Credit;
        public bool IsDebit => type == AccountMovementType.Debit;
    }
}