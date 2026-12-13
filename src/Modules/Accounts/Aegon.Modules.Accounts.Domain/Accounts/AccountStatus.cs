namespace Aegon.Modules.Accounts.Domain.Accounts;

public enum AccountStatus
{
    Active,
    Blocked
}

public static class AccountStatusExtensions
{
    extension(AccountStatus status)
    {
        public bool IsActive => status == AccountStatus.Active;
        public bool IsBlocked => status == AccountStatus.Blocked;
    }
}