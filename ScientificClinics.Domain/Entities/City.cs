using System.ComponentModel.DataAnnotations;

namespace ScientificClinics.Domain.Entities
{
     
        public class City
        {
            public int Id { get; set; }

            [Required]
            [StringLength(50)]
            [Display(Name = "Arabic City name")]
            public string ArCityName { get; set; }

            [Required]
            [StringLength(50)]
            [Display(Name = "English City name")]
            public string EnCityName { get; set; }

            [Required]
            public int CountryId { get; set; }
            public Country Country { get; set; }
        }
}