using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScientificClinics.Application.Dtos
{
    public class ClinicCategoryDto
    {
        public class ClinicCategoryDtoForAdd
        {
            public int? Id { get; set; }
            [Required(ErrorMessage = "ادخل اسم القسم")]

            [Display(Name = "Category Name")]
            [UniqueMainCategory]
            public string Name { get; set; }

            [Required(ErrorMessage = "قم برفع صورة مناسبة")]

            [Display(Name = "Image")]
            public IFormFile ImageFile { get; set; }

            [Required(ErrorMessage = "ادخل وصف للقسم")]

            [Display(Name = "Description")]
            public string Description { get; set; }

        }
        public class ClinicCategoryDtoForUpdate
        {
            public int Id { get; set; }
            [Required(ErrorMessage = "ادخل اسم القسم")]
            [Display(Name = "Category Name")]
            [UniqueMainCategory]
            public string Name { get; set; }

            [Display(Name = "الصورة")]
             public IFormFile? ImageFile { get; set; }
            public string? ImageUrl { get; set; }

            [Display(Name = "Description")]
            public string Description { get; set; }
        }
        public class ClinicCategoryDtoForShow
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string ImageUrl { get; set; }
            public string Description { get; set; }
        }
        public class ClinicCategoryDtoForSelect
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }
    }
}
