namespace Aegon.Modules.Accounts.Domain.Accounts;

public enum AccountStatus
{
    Active,
    Blocked,
    Closed
}

public static class AccountStatusExtensions
{
    extension(AccountStatus status)
    {
        public bool IsActive => status == AccountStatus.Active;
        public bool IsBlocked => status == AccountStatus.Blocked;
        public bool IsClosed => status == AccountStatus.Closed;
    }
}