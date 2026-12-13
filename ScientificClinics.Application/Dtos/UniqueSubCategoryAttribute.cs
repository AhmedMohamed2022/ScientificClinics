using ScientificClinics.Domain.Entities;
using ScientificClinics.Infrastructure;
using static ScientificClinics.Application.Dtos.ClinicSubCategoryDto;
using System.ComponentModel.DataAnnotations;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

namespace ScientificClinics.Application.Dtos
{
    internal class UniqueSubCategoryAttribute :ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {

            string Newvalue = value.ToString();

            string Name = value.ToString();
            if (value == null)
            {
                return null;
            }
            ApplicationDbContext context = validationContext.GetService<ApplicationDbContext>();
            ClinicSubCategory categorydb = context.clinicSubCategories.FirstOrDefault(c => c.Name == Name&&c.IsDeleted==false);


            if (validationContext.ObjectType == typeof(ClinicSubCategoryDtoForUpdate))
            {
                ClinicSubCategoryDtoForUpdate categoryDto = (ClinicSubCategoryDtoForUpdate)validationContext.ObjectInstance;

                if ((categorydb != null && (categorydb.Id != categoryDto.Id)))
                {
                    return new ValidationResult("هذه القسم الفرعى موجود بالفعل ادخل اسماّ اخر");


                }
            }
            else if (validationContext.ObjectType == typeof(ClinicSubCategoryDtoForAdd))
            {
                ClinicSubCategoryDtoForAdd categoryDto = (ClinicSubCategoryDtoForAdd)validationContext.ObjectInstance;

                if ((categorydb != null))
                {
                    return new ValidationResult("هذه القسم الفرعى موجود بالفعل ادخل اسماّ اخر");


                }

            }

            return ValidationResult.Success;

        }
    }

}
