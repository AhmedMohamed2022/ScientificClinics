using ScientificClinics.Application.Dtos;
using ScientificClinics.Application.FileServices;
using ScientificClinics.Application.Security;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Domain.Interfaces;
using ScientificClinics.Infrastructure;

using ScientificClinics.Infrastructure.Repositories;
using ScientificClinics.Web.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using static ScientificClinics.Application.Dtos.AppointmentScheduleDto;
using static ScientificClinics.Web.Helpers.ConstentData;

namespace ScientificClinics.Application.AppointmentScheduleService
{
    public class AppointmentScheduleService:GenericRepository<AppointmentSchedule>, IAppointmentScheduleService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IFileService _fileService;
        private readonly ApplicationDbContext _dbContext;

        public AppointmentScheduleService(ApplicationDbContext dbContext,IUnitOfWork unitOfWork, IFileService fileService):base(dbContext)
        {
             _unitOfWork = unitOfWork;
            _fileService = fileService;
            _dbContext = dbContext;
        }

        // Clinic exists (not soft-deleted) and the actor owns it or is Admin.
        private AccessResult CheckClinic(int clinicId, Actor actor)
        {
            var ownerId = _dbContext.tblClinic
                .Where(C => C.Id == clinicId && !C.IsDeleted)
                .Select(C => new { C.ApplicationUserId })
                .FirstOrDefault();
            if (ownerId == null)
            {
                return AccessResult.NotFound;
            }
            return actor.IsAdmin || actor.Is(ownerId.ApplicationUserId) ? AccessResult.Ok : AccessResult.Forbidden;
        }

        // The schedule plus the access verdict, derived from the schedule's REAL clinic (never from a posted ClinicId).
        private (AccessResult Access, AppointmentSchedule? Schedule) FindManageable(int id, Actor actor)
        {
            AppointmentSchedule? schedule = _dbContext.appointmentSchedules.FirstOrDefault(A => A.Id == id);
            if (schedule == null)
            {
                return (AccessResult.NotFound, null);
            }
            var access = CheckClinic(schedule.ClinicId, actor);
            return access == AccessResult.Ok ? (AccessResult.Ok, schedule) : (access, null);
        }

        public AccessResult CanManageClinic(int clinicId, Actor actor) => CheckClinic(clinicId, actor);

        public (AccessResult Access, List<AppointmentSchedule> Schedules) GetForManagement(int clinicId, Actor actor)
        {
            var access = CheckClinic(clinicId, actor);
            if (access != AccessResult.Ok)
            {
                return (access, new List<AppointmentSchedule>());
            }
            return (AccessResult.Ok, _dbContext.appointmentSchedules.Where(A => A.ClinicId == clinicId).ToList());
        }

        public (AccessResult Access, AppointmentScheduleForAddDto? Data) GetForEdit(int id, Actor actor)
        {
            var (access, schedule) = FindManageable(id, actor);
            if (access != AccessResult.Ok)
            {
                return (access, null);
            }
            return (AccessResult.Ok, new AppointmentScheduleForAddDto()
            {
                Id = schedule!.Id,
                Day = schedule.day,
                From = schedule.from,
                To = schedule.to,
                ClinicId = schedule.ClinicId
            });
        }

        public ActionOutcome Create(AppointmentScheduleForAddDto dto, Actor actor)
        {
            var access = CheckClinic(dto.ClinicId, actor);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }

            AppointmentSchedule appointmentSchedule = new AppointmentSchedule()
            {
                day=dto.Day,
                from=dto.From,
                to=dto.To,
                ApplicationUserId=null,
                ClinicId=dto.ClinicId
            };
            Add(appointmentSchedule);
            _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented
            return ActionOutcome.Success();
        }

        public (ActionOutcome Outcome, int ClinicId) Delete(int id, Actor actor)
        {
            var (access, schedule) = FindManageable(id, actor);
            if (access != AccessResult.Ok)
            {
                return (ActionOutcome.FromAccess(access), 0);
            }
            int clinicId = schedule!.ClinicId;
            Delete(schedule);
            _unitOfWork.SaveChanges();
            return (ActionOutcome.Success(), clinicId);
        }

        public ActionOutcome Update(AppointmentScheduleForAddDto dto, Actor actor)
        {
            var (access, schedule) = FindManageable(dto.Id, actor);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }

            schedule!.day = dto.Day;
            schedule.from = dto.From;
            schedule.to = dto.To;
            _unitOfWork.SaveChanges();
            dto.ClinicId = schedule.ClinicId;   // never trust the posted ClinicId (it is used for the redirect)
            return ActionOutcome.Success();
        }

        public AppointmentSchedule GetByClinicID(int ClinicId, string Day)
        {
            int? indexOfDay = ConstentData.DayOfWeeks.FirstOrDefault(D => D.name == Day)?.id;
            AppointmentSchedule appointmentSchedule =
                _dbContext.appointmentSchedules.FirstOrDefault(A => A.ClinicId == ClinicId && A.day == indexOfDay);

            return appointmentSchedule;       


        }
        public List<AppointmentSchedule> GetByClinicID(int ClinicId)

        {
            List<AppointmentSchedule> appointmentSchedule =
                _dbContext.appointmentSchedules.Where(A => A.ClinicId == ClinicId ).ToList();

            return appointmentSchedule;

        }

        public List<int> GetDays(int ClinicId)
        {
           List<int> days =  _dbContext.appointmentSchedules.Where(A => A.ClinicId == ClinicId).Select(n=>n.day).ToList();
            return days;

        }
    }
}
