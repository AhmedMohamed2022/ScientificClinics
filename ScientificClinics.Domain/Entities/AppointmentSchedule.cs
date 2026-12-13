using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScientificClinics.Domain.Entities
{
    public class AppointmentSchedule
    {
        public int Id { get; set; }
        [Display(Name = "الباحث")]
        [StringLength(450)]
        [ForeignKey("Researcher")]
        public string? ApplicationUserId { get; set; }
        public ApplicationUser Researcher { get; set; }

        public  int day { set; get; }

        [Required(ErrorMessage = "اختر التوقيت المناسب")]
        public TimeOnly from { set; get; }
        [Required(ErrorMessage = "اختر التوقيت المناسب")]
        public TimeOnly to { set; get; }

        [ForeignKey("Clinic")]
        public int ClinicId { get; set; }
        public Clinic? Clinic { get; set; }
    }
}
