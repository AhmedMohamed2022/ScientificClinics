using ScientificClinics.Application.Reservations;

namespace ScientificClinics.Web.Models
{
    public class RoomViewModel
    {
        public MeetingRoom Room { get; set; } = null!;

        // Filled only while the room is open. The App Certificate is never part of a model.
        public string? AppId { get; set; }
        public string? Token { get; set; }
    }
}
