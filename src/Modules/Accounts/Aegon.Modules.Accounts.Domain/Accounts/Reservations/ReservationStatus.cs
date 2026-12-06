namespace Aegon.Modules.Accounts.Domain.Accounts.Reservations;

public enum ReservationStatus
{
    Open,
    Confirmed,
    Released
}

public static class ReservationStatusExtensions
{
    extension(ReservationStatus status)
    {
        public bool IsOpen => status == ReservationStatus.Open;
        public bool IsConfirmed => status == ReservationStatus.Confirmed;
        public bool IsReleased => status == ReservationStatus.Released;
    }
}