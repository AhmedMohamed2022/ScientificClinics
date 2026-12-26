using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScientificClinics.Domain.Entities
{
    /// <summary>
    /// Attendance of one Agora booking. The row exists from the moment the provider chooses the built-in room,
    /// and only bookings that have one are settled automatically. Times are in App:TimeZoneId.
    /// </summary>
    public class Meeting
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int ReservationId { get; set; }
        public DateTime? ProviderJoinedAt { get; set; }
        public DateTime? ProviderLeftAt { get; set; }
        public DateTime? PatientJoinedAt { get; set; }
        public DateTime? PatientLeftAt { get; set; }

        public ClinicReservation? Reservation { get; set; }
    }
}
