using Microsoft.EntityFrameworkCore;
using ScientificClinics.Application.AppointmentScheduleService;
using ScientificClinics.Application.ClinicReservationService;
using ScientificClinics.Application.Dtos;
using ScientificClinics.Application.FileServices;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Domain.Interfaces;
using ScientificClinics.Infrastructure;
using ScientificClinics.Web.Helpers;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Sockets;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using static ScientificClinics.Application.Dtos.AppointmentScheduleDto;
using static ScientificClinics.Application.Dtos.ClinicDto;


namespace ScientificClinics.Application.ClinicServices
{
    public class ClinicService : IClinicService
    {
        private readonly IGenericRepository<Clinic> _clinicRepository;
        private readonly IUnitOfWork _unitOfWork;
         private readonly IFileService _fileService;
        private readonly ApplicationDbContext _dbContext;
        private IAppointmentScheduleService _appointmentScheduleService;

        public ClinicService(IGenericRepository<Clinic> clinicRepository
            , IUnitOfWork unitOfWork, IAppointmentScheduleService appointmentScheduleService
            , IFileService fileService, ApplicationDbContext dbContext)
        {
            _clinicRepository = clinicRepository;
            _unitOfWork = unitOfWork;
            _fileService = fileService;
            _dbContext = dbContext;
            _appointmentScheduleService= appointmentScheduleService;
 
        }
        public void Create(ClinicDtoForAdd dto)
        {
            string imageUrl = "";
            if (dto.ImageFile != null)
            {
                imageUrl = _fileService.UploadImage(dto.ImageFile, "clinic");
            }
            Clinic newClinic = new Clinic()
            {
                CreatedAt = DateOnly.FromDateTime(DateTime.Now),
                Name = dto.Name,
                Description = dto.Description,
                ImageUrl = imageUrl,
                ApplicationUserId=dto.userId,
                ClinicSubCategoryId=dto.ClinicSubCategoryId,
                ClinicCategoryId= dto.ClinicCategoryId,
                Fees = decimal.Parse(dto.Fees.ToString()),
                FeesBeforeDiscount = dto.FeesBeforeDiscount!=null ? decimal.Parse(dto.FeesBeforeDiscount.ToString()): 0M,
                Mobile =dto.Mobile,
            };
            _clinicRepository.Add(newClinic);
            _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented
        }

        public void Delete(int id)
        {
            Clinic clinic = GetById(id);
            clinic.IsDeleted = true;
            //_clinicRepository.Delete(GetById(id));
            _unitOfWork.SaveChanges();
        }

        public IEnumerable<ClinicDtoForShow> GetAll()
        {
            var data = (from q in _clinicRepository.GetAll(d => d.IsDeleted == false)
                        select new ClinicDtoForShow
                        {
                            Id = q.Id,
                            Name = q.Name,
                            Description = q.Description,
                            ImageUrl = q.ImageUrl,
                           // CalenderLink= q.CalenderLink,
                            Mobile=q.Mobile,
                        }).AsEnumerable();
            return data;
        }

     

        public Clinic GetById(int id)
        {
            var data = _dbContext.tblClinic.Include(c=>c.ApplicationUser).FirstOrDefault(C => C.Id == id);

            return data;
        }
        public ClinicDtoForUpdate  GetByIdForEdit(int id)
        {
            var clinic = _clinicRepository.GetById(id);

            if (clinic == null)
                return null;

            var data = new ClinicDtoForUpdate
            {
                Id = clinic.Id,
                Name = clinic.Name,
                Description = clinic.Description,
                ImageUrl = clinic.ImageUrl,
               // CalenderLink=clinic.CalenderLink,
                Mobile=clinic.Mobile,
                Fees =clinic.Fees,
                FeesBeforeDiscount=clinic.FeesBeforeDiscount,
                ClinicCategoryId = clinic.ClinicCategoryId,
                ClinicSubCategoryId = clinic.ClinicSubCategoryId

            };

            return data;
        }
        public ClinicDtoForShow GetByIdForDetails(int id)
        {
            var clinic = GetById(id);

            if (clinic == null)
                return null;

            List<AppointmentScheduleForShowDto> schedules = _appointmentScheduleService
                .GetAll(A => A.ClinicId == id).Select(A => new AppointmentScheduleForShowDto()
                {
                    Id = A.Id,
                    From = A.from,
                    To = A.to,
                    Day = ConstentData.DayOfWeeks.FirstOrDefault(D => D.id == A.day).name
                }).ToList();

            var reviews = GetReviews(clinic.Id);

            var data = new ClinicDtoForShow
            {
                Id = clinic.Id,
                Name = clinic.Name,
                Description = clinic.Description,
                ImageUrl = clinic.ImageUrl,
                Mobile = clinic.Mobile,
                Fees = clinic.Fees,
                FeesBeforeDiscount = clinic.FeesBeforeDiscount,
                Researcher = clinic.ApplicationUser,
                appointments = schedules,
                Reviews = reviews
            };

            return data;
        }
        public List<ClinicDto.review> GetReviews(int ClinicId)
        {
            var reviews = _dbContext.clinicReservation.Include(R => R.PatientUser).Where(R => R.ClinicId == ClinicId).Select(R => new ClinicDto.review()
            {
                comment = R.ReviewByPatient,
                rating = R.Rating,
                userId = R.PatientUserId,
                userImage = R.PatientUser.ProfileImage,
                userName = R.PatientUser.ArName


            }).ToList();
            return reviews;
        }
        public void Update(ClinicDtoForUpdate dto)
        {

            Clinic clinic = GetById(dto.Id);

            string imageUrl = clinic.ImageUrl;
                if (dto.ImageFile != null)
                {
                    imageUrl = _fileService.UploadImage(dto.ImageFile, "clinic");
                }
                if (clinic != null)
                {
                    clinic.Name = dto.Name;
                    clinic.UpdatedAt = DateOnly.FromDateTime(DateTime.Now);
                    clinic.ImageUrl = imageUrl;
                    clinic.Description = dto.Description;
                    clinic.FeesBeforeDiscount = dto.FeesBeforeDiscount != null ? decimal.Parse(dto.FeesBeforeDiscount.ToString()) : 0M;
                   // clinic.CalenderLink = dto.CalenderLink;
                    clinic.ClinicCategoryId = dto.ClinicCategoryId;
                    clinic.ClinicSubCategoryId = dto.ClinicSubCategoryId;
                    clinic.Fees = decimal.Parse(dto.Fees.ToString());
                 }
                _clinicRepository.Update(clinic);
                _unitOfWork.SaveChanges();
            
        }

        public bool Verified(int id)
        {
            try
            {
                var clinic = _clinicRepository.GetById(id);

                if (clinic == null)
                    return false;
                clinic.IsVerified = true;
                _unitOfWork.SaveChanges();
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }


        }
    }
}
