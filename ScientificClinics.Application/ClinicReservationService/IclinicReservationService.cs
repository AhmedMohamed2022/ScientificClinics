using ScientificClinics.Application.Dtos;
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
        public Task<bool> Create(ClinicReserviationDto.ClinicReserviationDtoForAdd dto);
        public List<ClinicReserviationDto.ClinicReserviationDtoForShow> Get(string PatientUserId, string ClinicUserId);
        public List<ClinicReserviationDto.ClinicReserviationDtoForShow> GetAll();
        public ClinicReserviationDto.AppointmentAvailable DivideTime(string startTimeString, string endTimeString, int interval);
        public ClinicReserviationDto.AppointmentAvailable GetInterval(int clinicId, DateOnly date, int interval);
        public Task<bool> SendMessageByBalance(string TransformerId, string RecipientId, decimal value, string ClinicName);
        public bool IsReserved(TimeOnly start, TimeOnly end);
        public string FormatTime(TimeSpan time);
        public void PatientReview(int Id, int Rating, string Review);
        public bool IsResearcher(string userId);
         public Task<(bool Successed , string[] Errors)> Cancel(int Id);
        public Task<bool> AddComplaintByProvider(int Id, string Complaint);
        public Task<bool> AddComplaintByClient(int Id, string Complaint);
        public Task<bool> Approved(int Id, bool Approved);
        public int GetNewReservation(string userId);
         public Task<bool> CreateMetting(int Id, string MeetingLink);
        public int CalcMiSeconds(DateTime Appointmenttime);
        public ClinicReservation getReservation(int Id);
        public bool LeaveMeeting(int id, int TakenTime);
        public   Task<bool> FinishService(int Id);
        public Task<bool> FinishService2(int Id);
        public ClinicReserviationDtoForShow GetDetails(int id);


     }

}
