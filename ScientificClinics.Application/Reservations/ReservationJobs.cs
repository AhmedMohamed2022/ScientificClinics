using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ScientificClinics.Application.EmailService;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Infrastructure;
using ScientificClinics.Web.Helpers;

namespace ScientificClinics.Application.Reservations
{
    /// <summary>Time-driven work done by the system itself (no user, so no Actor). No controller may expose it.</summary>
    public interface IReservationJobs
    {
        /// <summary>Cancels requests nobody answered before their start time and returns the hold. Returns how many.</summary>
        Task<int> ExpireUnansweredAsync();

        /// <summary>
        /// Closes Agora bookings whose room has closed: the provider entered, so they are paid; otherwise the hold
        /// goes back. A patient complaint leaves the booking for an admin.
        /// </summary>
        Task SettleAgoraAsync();

        /// <summary>Reminds both parties of accepted bookings that start within 24 hours.</summary>
        Task SendRemindersAsync();
    }

    public class ReservationJobs : IReservationJobs
    {
        private readonly ApplicationDbContext _db;
        private readonly ClinicClock _clock;
        private readonly IEmailService _email;
        private readonly ILogger<ReservationJobs> _logger;

        public ReservationJobs(ApplicationDbContext db, ClinicClock clock, IEmailService email, ILogger<ReservationJobs> logger)
        {
            _db = db;
            _clock = clock;
            _email = email;
            _logger = logger;
        }

        public async Task<int> ExpireUnansweredAsync()
        {
            DateTime now = _clock.Now;
            DateOnly today = DateOnly.FromDateTime(now);
            var candidates = await _db.clinicReservation.AsNoTracking()
                .Include(r => r.Clinic).Include(r => r.PatientUser)
                .Where(r => r.ClinicReservationStatus == ConstentData.ClinicReservationStatus.Pending && r.Approved == null && r.AppointmentDate <= today)
                .ToListAsync();

            int expired = 0;
            foreach (var r in candidates.Where(r => ClinicClock.StartOf(r.AppointmentDate, r.startTime) <= now))
            {
                try
                {
                    if (!await _db.CancelAsync(r, approved: null)) continue;
                    expired++;
                    await _email.SendEmail(r.PatientUser!.Email!, "temp3.html", r.PatientUser.ArName,
                        $"تم الغاء حجزك فى العيادة {r.Clinic!.Name} لعدم الرد عليه قبل موعده", "الغاء الحجز");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Expiring reservation {ReservationId} failed.", r.Id);
                }
            }
            return expired;
        }

        public async Task SettleAgoraAsync()
        {
            DateTime now = _clock.Now;
            DateOnly today = DateOnly.FromDateTime(now);
            var candidates = await _db.clinicReservation.AsNoTracking()
                .Include(r => r.Clinic).Include(r => r.PatientUser)
                .Where(r => r.ClinicReservationStatus == ConstentData.ClinicReservationStatus.Pending && r.Approved == true
                            && r.MeetingProvider == MeetingProvider.Agora && r.AppointmentDate <= today
                            && (r.PatientComplaints == null || r.PatientComplaints == ""))
                .ToListAsync();

            foreach (var r in candidates)
            {
                if (now <= ReservationRules.RoomClosesAt(ReservationFacts.Of(r))) continue;
                try
                {
                    Meeting? attendance = await _db.Meetings.AsNoTracking().FirstOrDefaultAsync(m => m.ReservationId == r.Id);
                    if (attendance == null) continue;   // not tracked: left to the provider or an admin

                    if (attendance.ProviderJoinedAt != null)
                    {
                        if (!await _db.CompleteAsync(r, r.Clinic!.ApplicationUserId!, byAdmin: false))
                            _logger.LogWarning("Reservation {ReservationId} could not be settled; an admin should check it.", r.Id);
                    }
                    else if (await _db.CancelAsync(r, approved: true, unlessComplained: true))
                    {
                        await _email.SendEmail(r.PatientUser!.Email!, "temp3.html", r.PatientUser.ArName,
                            $"تم الغاء حجزك فى العيادة {r.Clinic!.Name} واعادة المبلغ لعدم حضور مقدم الخدمة", "الغاء الحجز");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Settling reservation {ReservationId} failed.", r.Id);
                }
            }
        }

        public async Task SendRemindersAsync()
        {
            DateTime now = _clock.Now;
            DateOnly today = DateOnly.FromDateTime(now);
            var candidates = await _db.clinicReservation
                .Include(r => r.Clinic).ThenInclude(c => c!.ApplicationUser)
                .Include(r => r.PatientUser)
                .Where(r => r.ClinicReservationStatus == ConstentData.ClinicReservationStatus.Pending && r.Approved == true
                            && !r.ReminderSent && r.AppointmentDate >= today && r.AppointmentDate <= today.AddDays(1))
                .ToListAsync();

            foreach (var r in candidates)
            {
                DateTime start = ClinicClock.StartOf(r.AppointmentDate, r.startTime);
                if (start <= now || start - now > TimeSpan.FromHours(24)) continue;

                string toProvider = await _email.SendEmailTo(r.Clinic!.ApplicationUser.Email!, "ServiceProviderMsg.html", r.Clinic.ApplicationUser.ArName,
                    r.AppointmentDate, r.startTime.ToString(), r.endTime.ToString(), "", "");
                string toPatient = await _email.SendEmail(r.PatientUser!.Email!, "temp3.html", r.PatientUser.ArName,
                    $"تذكير: لديك استشارة فى العيادة {r.Clinic.Name} بتاريخ {r.AppointmentDate:dd-MM-yyyy} الساعة {r.startTime}", "تذكير بموعد استشارة قادم");

                // Marked only when both were sent, so a mail outage is retried on the next round.
                if (toProvider == "Success" && toPatient == "Success")
                {
                    r.ReminderSent = true;
                    await _db.SaveChangesAsync();
                }
            }
        }
    }
}
