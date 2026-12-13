using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScientificClinics.Domain.Entities
{
    public class ClinicSubCategory : BaseEntity
    {
        [Required]
        [Display(Name = "Category Name")]
        public string Name { get; set; }

        [Display(Name = "Image")]
        public string ImageUrl { get; set; }

        [Display(Name = "Description")]
        public string Description { get; set; }

        // Navigation property: One category can have many clinics
        [ForeignKey("ClinicCategory")]
        public int ClinicCategoryId { get; set; }
        public ClinicCategory? ClinicCategory { get; set; }
    }
}
