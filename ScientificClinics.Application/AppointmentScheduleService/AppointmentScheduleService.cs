using ScientificClinics.Application.Dtos;
using ScientificClinics.Application.FileServices;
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

        public  void Create(AppointmentScheduleForAddDto dto)
        {
            string userId = null; //userId;
            AppointmentSchedule appointmentSchedule = new AppointmentSchedule()
            {
                day=dto.Day,
                from=dto.From,
                to=dto.To,
                ApplicationUserId=userId,
                ClinicId=dto.ClinicId

            };
            Add(appointmentSchedule);
            _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented

        }

         
        public void  Delete(int id)
        {
            AppointmentSchedule appointmentSchedule = GetById(id);
            if (appointmentSchedule != null)
            {
                Delete(appointmentSchedule);
                _unitOfWork.SaveChanges();
            }

        }

        

        public void Update(AppointmentScheduleForAddDto dto)
        {
            
                AppointmentSchedule appointmentSchedule = GetById(dto.Id);
                if (appointmentSchedule != null)
                {
                    appointmentSchedule.day = dto.Day;
                    appointmentSchedule.from = dto.From;
                    appointmentSchedule.to = dto.To;
                    Update(appointmentSchedule);
                    _unitOfWork.SaveChanges();
                }
            
            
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
