using ScientificClinics.Domain.Entities;
using ScientificClinics.Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static ScientificClinics.Application.Dtos.ClinicSubCategoryDto;

namespace ScientificClinics.Application.ClinicSubCategoryService
{
    public interface IClinicSubCategoryService :IGenericRepository<ClinicSubCategory>
    {
        IQueryable<ClinicSubCategoryDtoForShow> GetAll();
         IEnumerable<ClinicSubCategoryDtoForSelect> GetAllForSelectByCatId(int MainCatId);
        void Create(ClinicSubCategoryDtoForAdd dto);
        void Update(ClinicSubCategoryDtoForUpdate dto);
        void Delete(int id);
        ClinicSubCategoryDtoForUpdate GetByIdForEdit(int id);
       ClinicSubCategoryDtoForShow GetByIdForDetails(int id);
    }
}
