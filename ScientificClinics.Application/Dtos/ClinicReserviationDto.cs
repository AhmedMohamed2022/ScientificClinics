using ScientificClinics.Domain.Entities;
using ScientificClinics.Web.Helpers;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScientificClinics.Application.Dtos
{
    public class ClinicReserviationDto
    {
        public class ClinicReserviationDtoForAdd
        {
            public int Id { get; set; }

            [Required]
            public int ClinicId { get; set; }

            [Display(Name = "طالب الخدمة")]
            [StringLength(450)]
            public string? PatientUserId { get; set; }

            [Required(ErrorMessage = "ادخل الوقت اللازم للاستشارة")]
            [DisplayName("الوقت المطلوب")]
            public int ConsultationTimeinMinutes { get; set; } // ex 30 mins

            [Required(ErrorMessage = "السعر اللازم للأ ستشارة")]
            [DisplayName("سعر الأستشارة")]
            public decimal FeesConsultationTimeinMinutes { get; set; } // 10usd
            [Required]
            public ConstentData.ClinicReservationStatus? ClinicReservationStatus { get; set; } = ConstentData.ClinicReservationStatus.Pending;

            [Required(ErrorMessage = "ادخل تاريخ الموعد")]
            public DateOnly AppointmentDate { set; get; }//تاريخ الموعد

            public decimal ClinicFees { get; set; }
            [Required(ErrorMessage = "تم حجز اليوم كاملا ")]
            public string StartTime { get; set; }
            public string EndTime { get; set; }

            public List<int>?AllowDays { set; get; }  


        }

        public class ClinicReserviationDtoForShow
        {
            // Which buttons the list may show (same rules the service enforces).
            public bool CanCancel { get; set; }
            public bool CanAnswer { get; set; }
            public bool CanFinish { get; set; }
            public bool CanRefund { get; set; }
            public bool CanSetLink { get; set; }
            public bool CanRate { get; set; }
            public bool IsAgora { get; set; }

            public int Id { get; set; }

             public string ClinicName { get; set; }
 
             [DisplayName("الوقت")]
            public int ConsultationTimeinMinutes { get; set; } // ex 30 mins

            [DisplayName("سعر الأستشارة")]
            public decimal FeesConsultationTimeinMinutes { get; set; } // 10usd
            [DisplayName("الحالة")]
            public string  ClinicReservationStatus { get; set; }

             [DisplayName("تاريخ الموعد")]
            public DateOnly AppointmentDate { set; get; }//تاريخ الموعد

            [DisplayName("تاريخ الحجز")]
            public string ReservationDate { set; get; }//تاريخ الموعد
            public decimal ClinicFees { get; set; }
            [Required(ErrorMessage = "اختر الميعاد المناسب ")]
            [DisplayName("التوقيت")]
            public string Time  { get; set; }
            public string MeetingLink { get; set; }
            [DisplayName("طالب الخدمة")]
            public string Requester { set; get; }
            public string RequesterEmail { set; get; }
            public string RequesterPhone { set; get; }
            public string Researcher { set; get; }
            public string ResearcherEmail { set; get; }
            public string ResearcherPhone { set; get; }
            public CreateMeeting createMeeting { get; set; }
            public int Rating { get; set; }
            public string Note { get; set; }
            public bool Rated { get; set; }
            public bool? Approved { set; get; }
            public string? ProviderComplaints { get; set; }
            public string? PatientComplaints { get; set; }

        }
        public class AppointmentAvailable
        {
            public string start { set; get; }
            public string end { set; get; }
            public string Day { get; set; }
            public string Date { get; set; }
        }

        public class CreateMeeting
        {
            [Required]
            public int Id { get; set; }
            [Required(ErrorMessage = "ادخل رابط اجتماع صحيح ")]
            [DisplayName("رابط الأجتماع")]
            [MeetingLink]
            public string Link { get; set; }
        }

    }
}
