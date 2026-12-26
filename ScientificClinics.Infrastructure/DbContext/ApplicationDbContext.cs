using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ScientificClinics.Domain.Entities;

namespace ScientificClinics.Infrastructure
{
    public class ApplicationDbContext :IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {

        }

        public DbSet<Country> Countries { get; set; }
        public DbSet<Speciality> specialities { get; set; }
        public DbSet<Faculty> Faculties { set; get; }
        public DbSet<City> cities { set; get; }
        public DbSet<University> universities { set; get; }

        public DbSet<ClinicCategory> tblClinicCategory { get; set; }
        public DbSet<Clinic> tblClinic { get; set; }
        public DbSet<ClinicSubCategory> clinicSubCategories { get; set; }
        public DbSet<AppointmentSchedule> appointmentSchedules { get; set; }
        public DbSet<BookedAppointments> BookedAppointments { get; set; }
        public DbSet<ClinicReservation> clinicReservation { get; set; }
        public DbSet<Meeting> Meetings { get; set; }
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.Entity<Meeting>().HasOne(m => m.Reservation).WithOne()
                .HasForeignKey<Meeting>(m => m.ReservationId).OnDelete(DeleteBehavior.Cascade);

            List<IdentityRole> roles = new List<IdentityRole>()
             {
              new IdentityRole { Id = "2c5e174e-3b0e-446f-86af-483d56fd7210", Name = "Admin", NormalizedName = "ADMIN" },
              new IdentityRole { Id = "8e445865-a24d-4543-a6c6-9443d048cdb", Name = "User", NormalizedName = "USER" },
 
             };

            builder.Entity<IdentityRole>().HasData(roles);

            List<Country> countries = new List<Country>()
            {
                new Country {Id=1,ArCountryName="مصر",EnCountryName="Egypt", CountryCode="2344",
                Flag="nfknjkdfnjkgnfjk"
                    ,ShortName="EG"},
            };
            builder.Entity<Country>().HasData(countries);
            List<City> cities = new List<City>()
            {
                 new City {Id=1,CountryId=1,ArCityName="القاهرة",EnCityName="Cairo"},
                 new City {Id=2,CountryId=1,ArCityName="اسيوط",EnCityName="Assiut"}

            };
            builder.Entity<City>().HasData(cities);
            List<Speciality> specialities = new List<Speciality>()
            {
                 new Speciality {Id=1,EnSpecialityName="Information System", Name="نظم معلومات"},
                 new Speciality {Id=2,EnSpecialityName="Computer Science", Name="علوم حاسب"},

            };
            builder.Entity<Speciality>().HasData(specialities);
            List<University> universities = new List<University>()
            {
                 new University {Id=1,CountryId=1, EnUniversityName="Cairo University",ArUniversityName="جامعة القاهرة"},
                 new University {Id=2,CountryId=1, EnUniversityName="Assiut University",ArUniversityName="جامعة اسيوط"},

            };
            builder.Entity<University>().HasData(universities);
            List<Faculty> faculties = new List<Faculty>()
            {
                 new Faculty {Id=1, CityId=1, SpecialityId=1,EnFacultyName="Faculty of computer and informations", ArFacultyName="كلية الحاسبات والمعلومات", UniversityId=1},
                 new Faculty {Id=2, CityId=2, SpecialityId=1,EnFacultyName="Faculty of computer and informations", ArFacultyName="كلية الحاسبات والمعلومات", UniversityId=2},

            };
            builder.Entity<Faculty>().HasData(faculties);



        }
    }
}
