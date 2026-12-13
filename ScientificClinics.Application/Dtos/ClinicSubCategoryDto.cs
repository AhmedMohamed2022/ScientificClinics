using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScientificClinics.Application.Dtos
{
    public class ClinicSubCategoryDto
    {
        public class ClinicSubCategoryDtoForAdd
        {
            [Required(ErrorMessage = "ادخل اسم القسم")]

            [Display(Name = "Category Name")]
            [UniqueSubCategory]
            public string Name { get; set; }

            [Required(ErrorMessage = "قم برفع صورة مناسبة")]

            [Display(Name = "Image")]
            public IFormFile ImageFile { get; set; }

            [Required(ErrorMessage = "ادخل وصف للقسم")]

            [Display(Name = "Description")]
            public string Description { get; set; }
            [Required(ErrorMessage = "اختار القسم")]
            public int mainCategoryId { get; set; }

        }
        public class ClinicSubCategoryDtoForUpdate
        {
            public int Id { get; set; }
            [Required(ErrorMessage = "ادخل اسم القسم")]
            [Display(Name = "Category Name")]
            [UniqueSubCategory]
            public string Name { get; set; }

            [Display(Name = "الصورة")]
            public IFormFile? ImageFile { get; set; }
            public string? ImageUrl { get; set; }

            [Display(Name = "Description")]
            public string Description { get; set; }
            [Required(ErrorMessage ="اختار القسم")]
            public int mainCategoryId { get; set; }
        }
        public class ClinicSubCategoryDtoForShow
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string ImageUrl { get; set; }
            public string Description { get; set; }
            public string MainCatgoryName { get; set; }
        }
        public class ClinicSubCategoryDtoForSelect
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }
    }
}
