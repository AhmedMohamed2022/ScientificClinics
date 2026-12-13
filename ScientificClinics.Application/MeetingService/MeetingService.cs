using ScientificClinics.Application._ِAccountService;
using ScientificClinics.Application.AppointmentScheduleService;
using ScientificClinics.Application.ClinicServices;
using ScientificClinics.Application.EmailService;
using ScientificClinics.Application.FileServices;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Domain.Interfaces;
using ScientificClinics.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ScientificClinics.Application.MeetingService
{
    internal class MeetingService:IMeetingService
    {
        private readonly ApplicationDbContext _dbContext;
        public MeetingService(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public Task<(bool Successed, string[] Errors)> Add(string UID, string channel)
        {
            throw new NotImplementedException();
        }
    }
}
