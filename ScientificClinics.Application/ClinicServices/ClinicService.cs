using Microsoft.EntityFrameworkCore;
using ScientificClinics.Application.AppointmentScheduleService;
using ScientificClinics.Application.ClinicReservationService;
using ScientificClinics.Application.Dtos;
using ScientificClinics.Application.FileServices;
using ScientificClinics.Application.Security;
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
        // The clinic if it exists (and is not soft-deleted) and the actor may manage it: owner or Admin.
        private (AccessResult Access, Clinic? Clinic) FindManageable(int id, Actor actor)
        {
            Clinic? clinic = _dbContext.tblClinic.FirstOrDefault(C => C.Id == id && !C.IsDeleted);
            if (clinic == null)
            {
                return (AccessResult.NotFound, null);
            }
            if (!actor.IsAdmin && !actor.Is(clinic.ApplicationUserId))
            {
                return (AccessResult.Forbidden, null);
            }
            return (AccessResult.Ok, clinic);
        }

        public AccessResult CanManage(int id, Actor actor) => FindManageable(id, actor).Access;

        public ActionOutcome Create(ClinicDtoForAdd dto, Actor actor)
        {
            if (!actor.IsSignedIn)
            {
                return ActionOutcome.Forbidden();
            }
            string imageUrl = "";
            if (dto.ImageFile != null)
            {
                string? stored = _fileService.UploadImage(dto.ImageFile, "clinic");
                if (stored == null) return ActionOutcome.Failure("الصورة غير مقبولة (jpg أو png أو webp بحجم لا يتجاوز 2 ميجا)");
                imageUrl = stored;
            }
            Clinic newClinic = new Clinic()
            {
                CreatedAt = DateOnly.FromDateTime(DateTime.Now),
                Name = dto.Name,
                Description = dto.Description,
                ImageUrl = imageUrl,
                ApplicationUserId=actor.UserId,
                ClinicSubCategoryId=dto.ClinicSubCategoryId,
                ClinicCategoryId= dto.ClinicCategoryId,
                Fees = decimal.Parse(dto.Fees.ToString()),
                FeesBeforeDiscount = dto.FeesBeforeDiscount!=null ? decimal.Parse(dto.FeesBeforeDiscount.ToString()): 0M,
                Mobile =dto.Mobile,
            };
            _clinicRepository.Add(newClinic);
            _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented
            return ActionOutcome.Success();
        }

        public ActionOutcome Delete(int id, Actor actor)
        {
            var (access, clinic) = FindManageable(id, actor);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }
            clinic!.IsDeleted = true;
            //_clinicRepository.Delete(GetById(id));
            _unitOfWork.SaveChanges();
            return ActionOutcome.Success();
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
        public (AccessResult Access, ClinicDtoForUpdate? Data) GetByIdForEdit(int id, Actor actor)
        {
            var (access, clinic) = FindManageable(id, actor);

            if (access != AccessResult.Ok)
                return (access, null);

            var data = new ClinicDtoForUpdate
            {
                Id = clinic!.Id,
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

            return (AccessResult.Ok, data);
        }
        public ClinicDtoForShow GetByIdForDetails(int id)
        {
            var clinic = GetById(id);

            if (clinic == null || clinic.IsDeleted)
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
                IsVerified = clinic.IsVerified,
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
        public ActionOutcome Update(ClinicDtoForUpdate dto, Actor actor)
        {
            // The clinic is looked up by the posted id and then checked against the signed-in actor.
            var (access, clinic) = FindManageable(dto.Id, actor);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }

            string imageUrl = clinic!.ImageUrl;
            if (dto.ImageFile != null)
            {
                string? stored = _fileService.UploadImage(dto.ImageFile, "clinic");
                if (stored == null) return ActionOutcome.Failure("الصورة غير مقبولة (jpg أو png أو webp بحجم لا يتجاوز 2 ميجا)");
                imageUrl = stored;
            }

            clinic.Name = dto.Name;
            clinic.UpdatedAt = DateOnly.FromDateTime(DateTime.Now);
            clinic.ImageUrl = imageUrl;
            clinic.Description = dto.Description;
            clinic.FeesBeforeDiscount = dto.FeesBeforeDiscount != null ? decimal.Parse(dto.FeesBeforeDiscount.ToString()) : 0M;
            // clinic.CalenderLink = dto.CalenderLink;
            clinic.ClinicCategoryId = dto.ClinicCategoryId;
            clinic.ClinicSubCategoryId = dto.ClinicSubCategoryId;
            clinic.Fees = decimal.Parse(dto.Fees.ToString());
            _clinicRepository.Update(clinic);
            _unitOfWork.SaveChanges();
            return ActionOutcome.Success();
        }

        public ActionOutcome Verified(int id, Actor actor)
        {
            // Admin only, enforced here as well as by [Authorize(Roles = "Admin")] on the action.
            if (!actor.IsAdmin)
            {
                return ActionOutcome.Forbidden();
            }

            try
            {
                var clinic = _dbContext.tblClinic.FirstOrDefault(C => C.Id == id && !C.IsDeleted);

                if (clinic == null)
                    return ActionOutcome.NotFound();
                clinic.IsVerified = true;
                _unitOfWork.SaveChanges();
                return ActionOutcome.Success();
            }
            catch (Exception)
            {
                return ActionOutcome.Failure();
            }


        }
    }
}
