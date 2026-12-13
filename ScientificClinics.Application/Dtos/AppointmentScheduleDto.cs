using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScientificClinics.Application.Dtos
{
    public class AppointmentScheduleDto
    {
      
           public class AppointmentScheduleForAddDto
        {
            public int Id { get; set; }

            [Required(ErrorMessage = "اختر اليوم")]
            public int Day { get; set; }
            [Required(ErrorMessage = "اختر التوقيت المناسب")]
            public TimeOnly From { get; set; }
            [Required(ErrorMessage = "اختر التوقيت المناسب")]
            public TimeOnly To { get; set; }
            public int ClinicId { get; set; }

        }
        public class AppointmentScheduleForShowDto
        {
            public int Id { get; set; }
            public string Day { get; set; }
            public TimeOnly From { get; set; }
            public TimeOnly To { get; set; }

        }


    }
}
