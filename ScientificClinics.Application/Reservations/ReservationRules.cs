using ScientificClinics.Domain.Entities;
using ScientificClinics.Web.Helpers;

namespace ScientificClinics.Application.Reservations
{
    /// <summary>The values that decide what may happen to a booking.</summary>
    public class ReservationFacts
    {
        public ConstentData.ClinicReservationStatus Status { get; set; }
        public bool? Approved { get; set; }
        public MoneyState Money { get; set; }
        public DateOnly Date { get; set; }
        public TimeOnly Start { get; set; }
        public TimeOnly End { get; set; }
        public bool Rated { get; set; }
        public string? PatientComplaint { get; set; }
        public MeetingProvider Meeting { get; set; }
        /// <summary>Attendance is tracked for this booking and the provider has not entered the room.</summary>
        public bool ProviderAbsent { get; set; }

        public static ReservationFacts Of(ClinicReservation r) => new()
        {
            Status = r.ClinicReservationStatus, Approved = r.Approved, Money = r.MoneyState, Date = r.AppointmentDate,
            Start = r.startTime, End = r.endTime, Rated = r.Rated, PatientComplaint = r.PatientComplaints, Meeting = r.MeetingProvider
        };
    }

    /// <summary>
    /// The booking state machine. The service enforces these rules and the list pages use the same ones to decide
    /// which buttons to show.
    ///   Requested = Pending, not answered.  Accepted = Pending, approved.  Completed = Confirmed.  Cancelled.
    /// </summary>
    public static class ReservationRules
    {
        public static readonly TimeSpan PatientCancelNotice = TimeSpan.FromHours(48);
        public static readonly TimeSpan JoinGrace = TimeSpan.FromMinutes(10);

        public static bool IsRequested(ReservationFacts f) => f.Status == ConstentData.ClinicReservationStatus.Pending && f.Approved == null;
        public static bool IsAccepted(ReservationFacts f) => f.Status == ConstentData.ClinicReservationStatus.Pending && f.Approved == true;
        public static bool IsOpen(ReservationFacts f) => f.Status == ConstentData.ClinicReservationStatus.Pending;

        private static DateTime Start(ReservationFacts f) => ClinicClock.StartOf(f.Date, f.Start);
        private static DateTime End(ReservationFacts f) => ClinicClock.EndOf(f.Date, f.Start, f.End);

        public static bool CanAnswer(ReservationFacts f, DateTime now) => IsRequested(f) && now < Start(f);

        public static bool PatientCanCancel(ReservationFacts f, DateTime now) =>
            (IsRequested(f) && now < Start(f)) || (IsAccepted(f) && Start(f) - now >= PatientCancelNotice);

        public static bool ProviderCanCancel(ReservationFacts f, DateTime now) => IsOpen(f) && now < Start(f);

        public static bool ProviderCanFinish(ReservationFacts f, DateTime now) =>
            IsAccepted(f) && now >= End(f) && string.IsNullOrEmpty(f.PatientComplaint) && !f.ProviderAbsent;

        public static bool AdminCanFinish(ReservationFacts f) => IsAccepted(f);

        public static bool CanRefund(ReservationFacts f) =>
            f.Status == ConstentData.ClinicReservationStatus.Confirmed && f.Money == MoneyState.Released;

        public static DateTime RoomOpensAt(ReservationFacts f) => Start(f) - JoinGrace;
        public static DateTime RoomClosesAt(ReservationFacts f) => End(f) + JoinGrace;

        // Once an Agora room has opened the meeting type is locked, so a provider cannot switch away to avoid the no-show refund.
        public static bool CanSetMeeting(ReservationFacts f, DateTime now) =>
            IsAccepted(f) && now <= RoomClosesAt(f) && !(f.Meeting == MeetingProvider.Agora && now >= RoomOpensAt(f));

        public static bool CanRate(ReservationFacts f) => f.Status == ConstentData.ClinicReservationStatus.Confirmed && !f.Rated;
    }
}
