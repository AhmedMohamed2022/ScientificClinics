using ScientificClinics.Web.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace ScientificClinics.Domain.Entities
{
    public class ClinicReservation
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey("Clinic")]
        public int ClinicId { get; set; }
        public Clinic? Clinic { get; set; }


        [Display(Name = "طالب الخدمة")]
        [StringLength(450)]
        [ForeignKey("PatientUser")]
        public string PatientUserId { get; set; }
        public ApplicationUser? PatientUser { get; set; }

        public int ConsultationTimeinMinutes { get; set; } // ex 30 mins

        public decimal FeesConsultationTimeinMinutes { get; set; } // 10usd

        public bool IsPaid { get; set; }

        public MoneyState MoneyState { get; set; }


        // Reservation status
        [Required]
        public ConstentData.ClinicReservationStatus ClinicReservationStatus { get; set; } // e.g., Pending, Confirmed, Cancelled

        // Rating system
        public int Rating { get; set; } // Rating by patient (1-5 scale)

        public bool Rated { get; set; }
        // Reviews and communication methods
        public string? ReviewByPatient { get; set; } //public

        //[MaxLength(255)]
        public string? ChannelName { get; set; } //zoom, meet, agora 
        public bool ReminderSent { get; set; }
        public bool? Approved { get; set; }

        // Next appointment (for follow-ups)
        [DisplayFormat(DataFormatString = "{0:d}")]
        [DataType(DataType.Date)]
        public DateTime? NextAppointmentDate { get; set; }
        public int DayOfWeek { get; set; }
        public DateOnly AppointmentDate { set; get; }//تاريخ الموعد
        public DateTime BookingDate { set; get; }//تاريخ الحجز
        public TimeOnly startTime { set; get; }
        public TimeOnly endTime { set; get; }

        public string?  ProviderComplaints { get; set; }
        public string?  PatientComplaints { get; set; }

    }
}

    

