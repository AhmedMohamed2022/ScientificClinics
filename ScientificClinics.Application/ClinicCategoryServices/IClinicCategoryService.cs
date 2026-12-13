using ScientificClinics.Application.Dtos;
using ScientificClinics.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static ScientificClinics.Application.Dtos.ClinicCategoryDto;

namespace ScientificClinics.Application.ClinicCategoryServices
{
    public interface IClinicCategoryService
    {
        IEnumerable<ClinicCategoryDtoForShow> GetAll();
        IEnumerable<ClinicCategoryDtoForSelect> GetAllForSelect();
        void Create(ClinicCategoryDtoForAdd dto);
        void Update(ClinicCategoryDtoForUpdate dto);
        void Delete(int id);
        ClinicCategoryDtoForUpdate GetByIdForEdit(int id);
       ClinicCategoryDtoForShow GetByIdForDetails(int id);
    }
}
