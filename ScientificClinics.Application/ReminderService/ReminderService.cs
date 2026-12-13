using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ScientificClinics.Application.EmailService;
using ScientificClinics.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScientificClinics.Application.ReminderService
{
    public class ReminderService : IHostedService  
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private Timer _timer;
         
 

        public ReminderService(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
          }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            _timer = new Timer(SendReminders, null, TimeSpan.Zero, TimeSpan.FromHours(24));
            return Task.CompletedTask;
        }

        private async void SendReminders(object state)
        {
            using var scope = _scopeFactory.CreateScope();
           var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
           var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

            var tomorrow = DateTime.Now.AddDays(1).Date;

            var meetings = context.clinicReservation.
                Include(R=>R.Clinic).ThenInclude(R=>R.ApplicationUser)
                .Where(R => R.AppointmentDate == DateOnly.FromDateTime(tomorrow)&& R.ReminderSent == false)
                .ToList();

            foreach (var meeting in meetings)
            {
                string Result = await emailService.SendEmailTo(meeting.Clinic.ApplicationUser.Email, "ServiceProviderMsg.html", meeting.Clinic.ApplicationUser.ArName, meeting.AppointmentDate, meeting.startTime.ToString(), meeting.endTime.ToString(),"","");
                meeting.ReminderSent = true;

            }
            //emailService.SendEmail(
            //    meeting.UserEmail,
            //    "Meeting Reminder",
            //    $"You have a meeting scheduled for {meeting.MeetingDate}."
            //);

            // meeting.ReminderSent = true;
            context.SaveChanges();

            // context.SaveChanges();
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            _timer?.Dispose();
            return Task.CompletedTask;
        }
    }
}
