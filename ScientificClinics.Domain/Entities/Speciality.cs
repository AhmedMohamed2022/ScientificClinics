using System.ComponentModel.DataAnnotations;

namespace ScientificClinics.Domain.Entities
{
    public class Speciality
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; }

        [Required]
        [StringLength(100)]
        public string EnSpecialityName { get; set; }

    }
}