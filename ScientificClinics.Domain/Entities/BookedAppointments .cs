using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScientificClinics.Domain.Entities
{
    public class BookedAppointments
    {
        public int Id { get; set; }
        public TimeOnly Time { set; get; }
        public TimeOnly startTime { set; get; }
        public TimeOnly endTime { set; get; }
 
        [ForeignKey("ClinicReservation")]
        public int ReservationId { get; set; }
        public ClinicReservation ClinicReservation { set; get; }    

    }
}
