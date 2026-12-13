using ScientificClinics.Application.Dtos;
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
        void Create(ClinicDto.ClinicDtoForAdd dto);
        void Update(ClinicDtoForUpdate dto);
        void Delete(int id);
        public Clinic GetById(int id);

        ClinicDtoForUpdate GetByIdForEdit(int id);
        ClinicDtoForShow GetByIdForDetails(int id);
        bool Verified(int id);
        public List<ClinicDto.review> GetReviews(int ClinicId);

    }
}
