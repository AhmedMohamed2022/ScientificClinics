using ScientificClinics.Application.AppointmentScheduleService;
using ScientificClinics.Application.ClinicCategoryServices;
using ScientificClinics.Application.ClinicServices;
using ScientificClinics.Application.ClinicSubCategoryService;
using ScientificClinics.Application.ClinicReservationService;
using ScientificClinics.Application.FileServices;
using ScientificClinics.Application._ِAccountService;
using ScientificClinics.Application.EmailService;
using ScientificClinics.Application.ReminderService;
using ScientificClinics.Application.Reservations;
using ScientificClinics.Application.AgoraTokens;
using ScientificClinics.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ScientificClinics.Web.DependenyInjection
{
    public static class ApiServiceRegistration
    {
        public static void AddApiDependencies(this IServiceCollection services)
        {
            // Register services
            services.AddScoped<IClinicCategoryService, ClinicCategoryService>();
            services.AddScoped<IClinicSubCategoryService, ClinicSubCategoryService>();
            services.AddScoped<IClinicService, ClinicService>();
            services.AddScoped<IclinicReservationService, ClinicReservationService>();
            services.AddScoped<IAppointmentScheduleService, AppointmentScheduleService>();
            services.AddScoped<IAccountService, AccountService>();

            services.AddScoped<IFileService, FileService>();
            services.AddScoped<IEmailService, EmailService>();
            services.AddSingleton<IAgoraTokenService, AgoraTokenService>();
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<ClinicClock>();
            services.AddScoped<IReservationJobs, ReservationJobs>();
            services.AddHostedService<ReminderService>();



            // Other API-specific dependencies can be added here
        }
    }
}
