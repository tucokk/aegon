namespace Aegon.Modules.Accounts.Domain.Accounts;

public enum AccountStatus
{
    Active
}

public static class AccountStatusExtensions
{
    extension(AccountStatus status)
    {
        public bool IsActive => status == AccountStatus.Active;
    }
}