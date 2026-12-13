using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScientificClinics.Application.EmailService
{
    public interface IEmailService
    {
        public Task<string> SendEmail(string Email , string Link);
        public Task<string> NewReservation(string Email, string username, string clinicnName, string date, string startTime, string endTime, int minutes, string Link);
        public Task<string> SendEmailTo(string ProviderEmail, string page, string username, DateOnly date, string start, string end, string Link=null, string Link2=null);
        public Task<string> SendComplaint(string ProviderEmail, string AdminName, string UserName, string UserEmail, string Msg, string Link);
        public Task<string> FinishService(string ProviderEmail, string page, string subject, string UserName, decimal value, decimal CurrentBalance, string clinicName);
        public Task<string> SendEmail(string ProviderEmail, string page, string username, string Msg, string subject);

    }
}
