namespace Aegon.Modules.Accounts.Domain.Movements;

public enum MovementType
{
    Credit
}

public static class MovementTypeExtensions
{
    extension(MovementType type)
    {
        public bool IsCredit => type == MovementType.Credit;
    }
}