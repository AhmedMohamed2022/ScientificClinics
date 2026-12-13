using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScientificClinics.Domain.Entities
{
    public class Meeting
    {
        public int Id { get; set; }
        public string HosterUID { set; get; }
        public string? GuastUID { set; get; }
        public string channel { set; get; }
        public DateTime HosterJointime { set; get; }
        public DateTime? GuastJointime { set; get; }

        public int GuastdelayInSeconds { set; get; } = 0;
        public bool IsHosterLeave { set; get; }
        public bool IsGuastLeave { set; get; }=false;

    }
}
