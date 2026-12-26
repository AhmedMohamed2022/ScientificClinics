using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ScientificClinics.Application.AgoraTokens;
using ScientificClinics.Application.ClinicReservationService;
using ScientificClinics.Application.Reservations;
using ScientificClinics.Web.Models;
using ScientificClinics.Web.Security;

namespace ScientificClinics.Web.Controllers
{
    [Authorize]
    public class MeetingController : Controller
    {
        private readonly IclinicReservationService _reservations;
        private readonly IAgoraTokenService _agora;

        public MeetingController(IclinicReservationService reservations, IAgoraTokenService agora)
        {
            _reservations = reservations;
            _agora = agora;
        }

        // {id} is the reservation. A token exists only while the room is open and only for its two participants.
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult Room(int id)
        {
            var (access, room) = _reservations.GetRoom(id, User.ToActor());
            var denied = this.Denial(access);
            if (denied != null)
            {
                return denied;
            }
            if (!_agora.IsConfigured)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "الاجتماع المدمج غير مفعل حاليا");
            }

            var model = new RoomViewModel { Room = room! };
            if (room!.State == RoomState.Open)
            {
                model.AppId = _agora.AppId;
                model.Token = _agora.BuildToken(room.Channel, room.Uid, (uint)Math.Max(1, room.SecondsToClose));
            }
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Joined(int id) => await Attendance(id, joined: true);

        [HttpPost]
        public async Task<IActionResult> Left(int id) => await Attendance(id, joined: false);

        private async Task<IActionResult> Attendance(int id, bool joined)
        {
            var outcome = await _reservations.MarkAttendance(id, joined, User.ToActor());
            var denied = this.Denial(outcome);
            if (denied != null)
            {
                return denied;
            }
            return outcome.Succeeded ? Ok() : Conflict();
        }
    }
}
