using Microsoft.AspNetCore.Http;
using ScientificClinics.Domain.Entities;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScientificClinics.Application.Dtos
{
    public class ClinicDto
    {
        public class ClinicDtoForAdd
        {
            [Required(ErrorMessage = "أدخل اسم العيادة")]
            public string Name { get; set; }

            [Required(ErrorMessage = "أدخل وصف العيادة")]
            public string Description { get; set; }
            [Required(ErrorMessage = "أدخل رقم الهاتف ")]
            public string Mobile { get; set; }
            public string? CalenderLink { get; set; }

            [Required(ErrorMessage ="أدخل التكلفة")]
            public decimal Fees { get; set; }
            [DefaultValue(0.0)]
            public decimal? FeesBeforeDiscount { get; set; } 

            [Required(ErrorMessage = "قم برفع صورة مناسبة")]
            public IFormFile ImageFile { get; set; }

            [Required(ErrorMessage = "أختار القسم ")]
            [Display(Name = "القسم")]
            public int ClinicCategoryId { get; set; }
            [Required(ErrorMessage = "أختار القسم الفرعى ")]
            [Display(Name = "القسم الفرعى")]
            public int ClinicSubCategoryId { get; set; }
            public string? userId { get; set; }
 
  
        }
        public class ClinicDtoForUpdate
        {
            public int Id { get; set; }
            [Required(ErrorMessage = "أدخل اسم العيادة")]
            public string Name { get; set; }

            [Required(ErrorMessage = "أدخل وصف العيادة")]
            public string Description { get; set; }

            [Required(ErrorMessage = "أدخل رقم الهاتف ")]
            public string Mobile { get; set; }

            public string? CalenderLink { get; set; }

            [Required(ErrorMessage = "أدخل التكلفة")]
            public decimal Fees { get; set; }
            public decimal? FeesBeforeDiscount { get; set; } = default;
            public IFormFile? ImageFile { get; set; }
            public string? ImageUrl { get; set; }

            
            [Required(ErrorMessage = "أختار القسم ")]
            [Display(Name = "القسم")]
            public int ClinicCategoryId { get; set; }
            [Required(ErrorMessage = "أختار القسم الفرعى ")]
            [Display(Name = "القسم الفرعى")]
            public int ClinicSubCategoryId { get; set; }
        }
        public class ClinicDtoForShow
        {
            public bool IsVerified { get; set; }
            public int Id { get; set; }
            public string Name { get; set; }

            public string Description { get; set; }

            public string Mobile { get; set; }

            public string CalenderLink { get; set; }

            public decimal Fees { get; set; }
            public decimal FeesBeforeDiscount { get; set; }
            public string ImageUrl { get; set; }
            public string ClinicCategoryName { get; set; }
            public string ClinicSubCategoryName { get; set; }
            public bool isVerified { get; set; }
            public ApplicationUser Researcher { set; get; }
            public List<AppointmentScheduleDto.AppointmentScheduleForShowDto> appointments { get; set; }
            public List<review> Reviews { get; set; }


        }

        public class review
        {
            public string userId { set; get; }
            public string userName { get; set; }
            public string userImage { set; get; }
            public int rating { set; get; }
            public string comment { set; get; }
        }
    }
}
