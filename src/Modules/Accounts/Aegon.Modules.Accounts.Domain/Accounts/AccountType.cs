namespace Aegon.Modules.Accounts.Domain.Accounts;

public enum AccountType
{
    Payment
}

public static class AccountTypeExtensions
{
    extension(AccountType type)
    {
        public bool IsPayment => type == AccountType.Payment;
    }
}