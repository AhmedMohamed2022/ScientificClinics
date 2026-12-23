using ScientificClinics.Application.Dtos;
using ScientificClinics.Application.Security;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static ScientificClinics.Application.Dtos.ClinicDto;
using static ScientificClinics.Application.Dtos.AppointmentScheduleDto;
using Microsoft.Win32;
using static ScientificClinics.Application.Dtos.ClinicReserviationDto;
using Microsoft.AspNetCore.Mvc;

namespace ScientificClinics.Application.ClinicReservationService
{
    public interface IclinicReservationService : IGenericRepository<ClinicReservation>
    {
      
        public ClinicReservation GetRereservetionByTime(TimeOnly start, TimeOnly end);
        public ClinicReservation GetLastReservationsByClinicId(int ClinicId, DayOfWeek day);
        // Phase 2: every state change takes the Actor and is checked in the service (patient / provider / admin per method).
        /// <summary>Books for the actor (PatientUserId is always the actor). Returns false when nothing was saved.</summary>
        public Task<bool> Create(ClinicReserviationDto.ClinicReserviationDtoForAdd dto, Actor actor);
        /// <summary>Bookings I made as a patient.</summary>
        public List<ClinicReserviationDto.ClinicReserviationDtoForShow> GetPatientBookings(Actor actor);
        /// <summary>Bookings on clinics I own.</summary>
        public List<ClinicReserviationDto.ClinicReserviationDtoForShow> GetProviderBookings(Actor actor);
        /// <summary>Admin only (throws UnauthorizedAccessException otherwise).</summary>
        public List<ClinicReserviationDto.ClinicReserviationDtoForShow> GetAll(Actor actor);
        /// <summary>The reservation if the actor is its patient or provider.</summary>
        public (AccessResult Access, ClinicReservation? Reservation) GetForParticipant(int id, Actor actor);
        public ClinicReserviationDto.AppointmentAvailable DivideTime(string startTimeString, string endTimeString, int interval);
        public ClinicReserviationDto.AppointmentAvailable GetInterval(int clinicId, DateOnly date, int interval);
        public Task<bool> SendMessageByBalance(string TransformerId, string RecipientId, decimal value, string ClinicName);
        public bool IsReserved(TimeOnly start, TimeOnly end);
        public string FormatTime(TimeSpan time);
        /// <summary>Patient of the reservation only.</summary>
        public ActionOutcome PatientReview(int Id, int Rating, string Review, Actor actor);
        /// <summary>Patient or provider of the reservation (within 48 h of booking), or Admin.</summary>
        public Task<ActionOutcome> Cancel(int Id, Actor actor);
        /// <summary>Provider of the reservation only.</summary>
        public Task<ActionOutcome> AddComplaintByProvider(int Id, string Complaint, Actor actor);
        /// <summary>Patient of the reservation only.</summary>
        public Task<ActionOutcome> AddComplaintByClient(int Id, string Complaint, Actor actor);
        /// <summary>Provider of the reservation only.</summary>
        public Task<ActionOutcome> Approved(int Id, bool Approved, Actor actor);
        public int GetNewReservation(string userId);
        /// <summary>Provider of the reservation only.</summary>
         public Task<ActionOutcome> CreateMeeting(int Id, string MeetingLink, Actor actor);
        public int CalcMiSeconds(DateTime Appointmenttime);
        public ClinicReservation getReservation(int Id);
        /// <summary>Admin only (until Phase 3 replaces it).</summary>
        public ActionOutcome LeaveMeeting(int id, int TakenTime, Actor actor);
        /// <summary>Provider of the reservation, or Admin. Money moves in one transaction; e-mails are sent after the commit.</summary>
        public   Task<ActionOutcome> FinishService(int Id, Actor actor);
        /// <summary>Admin only (refund direction).</summary>
        public Task<ActionOutcome> FinishService2(int Id, Actor actor);
        /// <summary>Admin only.</summary>
        public (AccessResult Access, ClinicReserviationDtoForShow? Data) GetDetails(int id, Actor actor);


     }

}
