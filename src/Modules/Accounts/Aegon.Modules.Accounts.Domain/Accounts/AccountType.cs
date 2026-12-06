namespace Aegon.Modules.Accounts.Domain.Accounts;

public enum AccountType
{
    Payment
}

public static class AccountTypeExtensions
{
    extension(AccountType accountType)
    {
        public bool IsPayment => accountType == AccountType.Payment;
    }
}