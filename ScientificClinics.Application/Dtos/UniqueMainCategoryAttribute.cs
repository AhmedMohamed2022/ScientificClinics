using Microsoft.Extensions.DependencyInjection;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Infrastructure;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static ScientificClinics.Application.Dtos.ClinicCategoryDto;

namespace ScientificClinics.Application.Dtos
{
    internal class UniqueMainCategoryAttribute:ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {

            string Newvalue=value.ToString();

            string Name = value.ToString();
            if (value == null)
            {
                return null;
            }
            ApplicationDbContext context = validationContext.GetService<ApplicationDbContext>();
            ClinicCategory categorydb = context.tblClinicCategory.FirstOrDefault(c => c.Name == Name&&c.IsDeleted==false);


            if (validationContext.ObjectType == typeof(ClinicCategoryDtoForUpdate))
            {
                ClinicCategoryDtoForUpdate categoryDto = (ClinicCategoryDtoForUpdate)validationContext.ObjectInstance;

                if ((categorydb != null && (categorydb.Id != categoryDto.Id)))
                {
                    return new ValidationResult("هذه القسم  موجود بالفعل ادخل اسماّ اخر");


                }
            }
            else if (validationContext.ObjectType == typeof(ClinicCategoryDtoForAdd))
            {
                ClinicCategoryDtoForAdd categoryDto = (ClinicCategoryDtoForAdd)validationContext.ObjectInstance;

                if ((categorydb != null))
                {
                    return new ValidationResult("هذه القسم  موجود بالفعل ادخل اسماّ اخر");


                }

            }
            
            return ValidationResult.Success;

         }
    }
}
