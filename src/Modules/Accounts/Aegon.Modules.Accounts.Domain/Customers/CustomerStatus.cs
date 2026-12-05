namespace Aegon.Modules.Accounts.Domain.Customers;

public enum CustomerStatus
{
    Active,
    Inactive
}

public static class CustomerStatusExtensions
{
    extension(CustomerStatus status)
    {
        public bool IsActive => status == CustomerStatus.Active;
        public bool IsInactive => status == CustomerStatus.Inactive;
    }
}