using ScientificClinics.Application.Dtos;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static ScientificClinics.Application.Dtos.AppointmentScheduleDto;
using static ScientificClinics.Application.Dtos.ClinicCategoryDto;

namespace ScientificClinics.Application.AppointmentScheduleService
{
    public interface IAppointmentScheduleService :IGenericRepository<AppointmentSchedule>
    {
        void Create(AppointmentScheduleForAddDto dto);
        void Update(AppointmentScheduleForAddDto dto);
        void Delete(int id);
        public List<int> GetDays(int ClinicId);
        AppointmentSchedule GetByClinicID(int ClinicID, string Day);
        public List<AppointmentSchedule> GetByClinicID(int ClinicId);

     }
}
