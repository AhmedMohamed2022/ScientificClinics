using System.ComponentModel.DataAnnotations;

namespace ScientificClinics.Web.Helpers
{
    public class ConstentData
    {
            public class Day
            {
                public int id { set; get; }
                public string name { set; get; }
            }
            public static List<Day> DayOfWeeks = new List<Day>
        {
           new Day(){id=6,name="السبت"},
           new Day(){id=0,name="الأحد"},
           new Day(){id=1,name="الأثنين"},
           new Day(){id=2,name="الثلاثاء"},
           new Day(){id=3,name="الأربعاء"},
           new Day(){id=4,name="الخميس"},
           new Day(){id=5,name="الجمعة"}

        };
            public enum GenderType
            {
                [Display(Name = "Unknown")]
                Unknown = 0,
                [Display(Name = "Male")]
                Male = 1,
                [Display(Name = "Female")]
                Female = 2
            };

            public enum StatusType
            {
                [Display(Name = "New")]
                New = 0,
                [Display(Name = "Active")]
                Active = 1,
                [Display(Name = "Inactive")]
                Inactive = 2,
                [Display(Name = "Suspended")]
                Suspended = 3,
                [Display(Name = "Suspicious")]
                Suspicious = 4,
                [Display(Name = "Organization")]
                Organization = 5
            };

            public enum ClinicReservationStatus
            {
                [Display(Name = "Pending")]
                Pending = 0,
                [Display(Name = "Confirmed")]
                Confirmed = 1,
                [Display(Name = "Cancelled")]
                Cancelled = 2,

            };

            public enum ClinicReservationCommunicationMethod
            {
                [Display(Name = "Video")]
                Video = 0,
                [Display(Name = "Phone")]
                Phone = 1,
                [Display(Name = "whatsapp")]
                whatsapp = 2,

            };

            public static string ARIDFormat(int arid)
            {
                string ss = arid.ToString("D8");
                ss = string.Format("{0}-{1}", ss.Substring(0, 4), ss.Substring(4, 4));
                return ss;
            }

        }

    }


    

