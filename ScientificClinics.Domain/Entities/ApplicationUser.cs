using System.ComponentModel.DataAnnotations;
  using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;
namespace ScientificClinics.Domain.Entities
{
    public class ApplicationUser : IdentityUser
    {
         
  
        [Display(Name = "ArName")]
        [Required(ErrorMessage = "RequiredFieldError")]
        [StringLength(50, ErrorMessage = "MinMaxTextFieldError", MinimumLength = 6)]
        public string ArName { get; set; }

        [Display(Name = "EnName")]
        public string? EnName { get; set; }

        [Display(Name = "DateofBirth")]
        public DateTime? DateofBirth { get; set; }

        [Display(Name = "ProfileImage")]
         public string? ProfileImage { get; set; }

        [Display(Name = "Summary")]
        public string? Summary { get; set; }


        [Display(Name = "CountryId")]
        [ForeignKey("Country")]
         public int? CountryId { get; set; }
        public Country? Country { get; set; }

        [Display(Name = "CityId")]
        [ForeignKey("City")]
        public int? CityId { get; set; }
        public City? City { get; set; }

        [Display(Name = "UniversityId")]
        [ForeignKey("University")]
        public int? UniversityId { get; set; }
        public University? University { get; set; }

        [Display(Name = "FacultyId")]
        [ForeignKey("Faculty")]
        public int? FacultyId { get; set; }
        public Faculty? Faculty { get; set; }

        
        [Display(Name = "Balance")]
        public decimal? Balance { get; set; }

        [Display(Name = "HoldingBalance")]
        public decimal? HoldingBalance { get; set; }

        [Display(Name = "CreditBalance")]
        public decimal? CreditBalance { get; set; }

        [Display(Name = "LastLogin")]
         public DateTime? LastLogin { get; set; }
        public bool IsDeleted { get; set; }




    }
}