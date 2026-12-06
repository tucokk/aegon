namespace Aegon.Modules.Accounts.Domain.Accounts;

public enum AccountStatus
{
    Active,
    AwaitingBlock,
    AwaitingClosing,
    Blocked,
    Closed
}

public static class AccountStatusExtensions
{
    extension(AccountStatus accountStatus)
    {
        public bool IsActive => accountStatus == AccountStatus.Active;
        public bool IsAwaitingClosing => accountStatus == AccountStatus.AwaitingClosing;
        public bool IsAwaitingBlock => accountStatus == AccountStatus.AwaitingBlock;
        public bool IsBlocked => accountStatus == AccountStatus.Blocked;
        public bool IsClosed => accountStatus == AccountStatus.Closed;
    }
}