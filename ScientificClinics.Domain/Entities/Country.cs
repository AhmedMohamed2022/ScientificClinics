using System.ComponentModel.DataAnnotations;

namespace ScientificClinics.Domain.Entities
{
    public class Country
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string ArCountryName { get; set; }

        [Required]
        [StringLength(50)]
        public string EnCountryName { get; set; }

        [StringLength(10)]
        public string CountryCode { get; set; }

        [StringLength(5, MinimumLength = 2)]
        public string ShortName { get; set; }

        [StringLength(50)]
        public string Flag { get; set; }

    }
}