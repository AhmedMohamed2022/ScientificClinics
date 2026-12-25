using ScientificClinics.Application.Dtos;
using ScientificClinics.Application.Security;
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
        // A schedule belongs to a clinic: only the clinic owner or Admin may read the management list, add, edit or delete.
        // Checked here, in the service, not only in the controller.
        ActionOutcome Create(AppointmentScheduleForAddDto dto, Actor actor);
        /// <summary>Changes day/from/to only. dto.ClinicId is overwritten with the stored clinic id (a schedule cannot be moved).</summary>
        ActionOutcome Update(AppointmentScheduleForAddDto dto, Actor actor);
        /// <summary>Returns the clinic id the schedule belonged to, so the caller can redirect to its list.</summary>
        (ActionOutcome Outcome, int ClinicId) Delete(int id, Actor actor);
        AccessResult CanManageClinic(int clinicId, Actor actor);
        (AccessResult Access, List<AppointmentSchedule> Schedules) GetForManagement(int clinicId, Actor actor);
        (AccessResult Access, AppointmentScheduleForAddDto? Data) GetForEdit(int id, Actor actor);
        public List<int> GetDays(int ClinicId);
        AppointmentSchedule GetByClinicID(int ClinicID, string Day);
        public List<AppointmentSchedule> GetByClinicID(int ClinicId);

     }
}
