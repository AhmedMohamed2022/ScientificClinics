using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScientificClinics.Domain.Entities
{
    public class Clinic:BaseEntity
    {
        [Required]
        public string Name { get; set; }

        public string Description { get; set; }

        public string Mobile { get; set; }

       // public string CalenderLink { get; set; } //calendly

        // Foreign key to ApplicationUser (ASP.NET Identity)
        [Display(Name = "الباحث")]
        [StringLength(450)]
        [ForeignKey("ApplicationUser")]
        public string? ApplicationUserId { get; set; }
        [Display(Name = "الباحث")]
        public ApplicationUser ApplicationUser { get; set; }

        // Status fields
        public bool IsOnline { get; set; }//????
        public DateTime? LastOnline { get; set; }/// ????????

        /// </summary>
        [Column(TypeName = "decimal(18, 2)")]
        public decimal Fees { get; set; } //fees for every 30 mins  5usd
        [Column(TypeName = "decimal(18, 2)")]

        public decimal FeesBeforeDiscount { get; set; } = 0; // ex 25 usd
        //public string Offer { get; set; }
        public bool IsVerified { get; set; }

        public string ImageUrl { get; set; }

        // Foreign key: Each clinic belongs to a category
        [Required]
        [ForeignKey("ClinicSubCategory")]
        public int ClinicSubCategoryId { get; set; }
        public ClinicSubCategory? ClinicSubCategory { get; set; }

        [ForeignKey("ClinicCategory")]
        public int ClinicCategoryId { get; set; }
        public ClinicCategory? ClinicCategory { get; set; }

        // Navigation property: One clinic can have many reservations
         public ICollection<ClinicReservation> ClinicReservations { get; set; }
        public ICollection<AppointmentSchedule> Appointments { get; set; }
    }
}
