using ScientificClinics.Application.Dtos;
using ScientificClinics.Application.Security;
using ScientificClinics.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static ScientificClinics.Application.Dtos.ClinicDto;

namespace ScientificClinics.Application.ClinicServices
{
    public interface IClinicService
    {
         IEnumerable<ClinicDtoForShow> GetAll();

        // Every state change takes the Actor and is checked HERE (owner of the clinic, or Admin), not only in the controller.
        // The clinic owner is always the actor; ClinicDtoForAdd.userId is ignored.
        ActionOutcome Create(ClinicDto.ClinicDtoForAdd dto, Actor actor);
        ActionOutcome Update(ClinicDtoForUpdate dto, Actor actor);
        ActionOutcome Delete(int id, Actor actor);
        /// <summary>Admin only.</summary>
        ActionOutcome Verified(int id, Actor actor);

        /// <summary>Ok when the clinic exists (not deleted) and the actor owns it or is Admin.</summary>
        AccessResult CanManage(int id, Actor actor);
        (AccessResult Access, ClinicDtoForUpdate? Data) GetByIdForEdit(int id, Actor actor);

        public Clinic GetById(int id);
        ClinicDtoForShow GetByIdForDetails(int id);
        public List<ClinicDto.review> GetReviews(int ClinicId);

    }
}
