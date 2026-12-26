namespace ScientificClinics.Application.Reservations
{
    public enum RoomState { NotAvailable, TooEarly, Open, Closed }

    public record MeetingRoom(int ReservationId, RoomState State, bool IsProvider, string ClinicName, string Channel, uint Uid,
        int SecondsToOpen, int SecondsToClose)
    {
        public const uint ProviderUid = 1;
        public const uint PatientUid = 2;
    }
}
