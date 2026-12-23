namespace Aegon.Modules.Bacen.Domain.Payments;

// Type of the account of a Pix user (ExternalCashAccountType1Code of the pacs.008)
public enum AccountType
{
    Checking,
    Savings,
    Payment,
    Salary
}
