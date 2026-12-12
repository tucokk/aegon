namespace Aegon.Modules.Accounts.Domain.Accounts;

public sealed record Agency(string Value)
{
    public static Agency Default => new("0001");
}