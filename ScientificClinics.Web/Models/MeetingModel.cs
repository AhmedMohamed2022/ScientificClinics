using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ScientificClinics.Web.Models
{
    public class MeetingModel  
    {
      public string token { get; set; }
       public uint uId { get; set; }
        public string appId { get; set; }
       public string channelName { get; set; }
       public int MeetinTime { set; get; } 


    }
    public class MeetingData
    {
        public string hoster { set; get; }
        public string channel { set; get; }
        public DateTime Jointime { set; get; }
        public int delayInSeconds { set; get; }
        public string status {set;get;}
    }
}
