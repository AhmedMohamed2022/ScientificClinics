using System.ComponentModel.DataAnnotations;

namespace ScientificClinics.Domain.Entities
{
    public class ClinicCategory:BaseEntity
    { 
        [Required]
        [Display(Name = "Category Name")]
        public string Name { get; set; }

        [Display(Name = "Image")]
        public string ImageUrl { get; set; }

        [Display(Name = "Description")]
        public string Description { get; set; }

        // Navigation property: One category can have many clinics
        public ICollection<ClinicSubCategory>? SubCategory { get; set; }
    }
}
