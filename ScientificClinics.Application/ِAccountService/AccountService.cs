using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ScientificClinics.Application.Dtos;
using ScientificClinics.Application.FileServices;
using ScientificClinics.Application.Security;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Domain.Interfaces;
using ScientificClinics.Infrastructure;
using ScientificClinics.Infrastructure.Repositories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static ScientificClinics.Application.Dtos.Account;

namespace ScientificClinics.Application._ِAccountService
{
    public class AccountService :GenericRepository<ApplicationUser>, IAccountService
    {
        private UserManager<ApplicationUser> _userManager;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IFileService _fileService;

        private ApplicationDbContext _dbContext;
        private readonly ILogger<AccountService> _logger;
        public AccountService(UserManager<ApplicationUser> userManager, IFileService fileService, IUnitOfWork unitOfWork, ApplicationDbContext dbContext, ILogger<AccountService> logger) :base(dbContext){ 
        
           _userManager = userManager;
            _logger = logger;
            _dbContext = dbContext;
            _unitOfWork=unitOfWork;
            _fileService=fileService;
        
        }
        public async Task<(bool Succeeded, string[] Errors)> RegisterAsync(ApplicationUser user, string password)
        {
            // SERIALIZABLE so two simultaneous "first" registrations cannot both become Admin
            // (one of them is rolled back and sees the generic failure message).
            // The transaction is never committed on a failure path, so disposing it rolls everything back.
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            try
            {
                var created = await _userManager.CreateAsync(user, password);
                if (!created.Succeeded)
                {
                    return (false, created.Errors.Select(e => e.Description).ToArray());
                }

                bool otherUsersExist = await _dbContext.Users.AnyAsync(u => u.Id != user.Id);
                string role = otherUsersExist ? "User" : "Admin";

                var roleResult = await _userManager.AddToRoleAsync(user, role);
                if (!roleResult.Succeeded)
                {
                    return (false, roleResult.Errors.Select(e => e.Description).ToArray());
                }

                await transaction.CommitAsync();
                return (true, Array.Empty<string>());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Registering user failed; the transaction was rolled back.");
                return (false, new[] { "عذرا فشل انشاء الحساب حاول مرة اخرى" });
            }
        }

        public async Task<bool> DeductBalance(string UserId, decimal Value)
        {
            try
            {
                ApplicationUser userdb = GetById(UserId); // Use Async version
                if (userdb.Balance >= Value)
                {
                    userdb.Balance -= Value;
                    _dbContext.Users.Update(userdb);
                    await _dbContext.SaveChangesAsync(); // Ensure changes are saved
                    return true;
                }
                return false;
            }
            catch(Exception ex)
            {

                return false;
            }

        }
        public async Task<ApplicationUser> GetAdminData()
        {
            return (await _userManager.GetUsersInRoleAsync("Admin")).FirstOrDefault();


        }

        public ApplicationUser GetByEmail(string UserId)
        {
            return _userManager.Users.FirstOrDefault(U => U.Email == UserId && U.IsDeleted == false);
        }

        public ApplicationUser GetById(string UserId)
        {
            return _userManager.Users.FirstOrDefault(U => U.Id == UserId && U.IsDeleted == false);

        }

        public  ApplicationUser GetData(string UserId)
        {
            ApplicationUser userDb = _userManager.Users
                .Include(u=>u.Country)
                .Include(u=>u.City)
                .Include(u => u.University)
                .Include(u=>u.Faculty)
                .ThenInclude(u=>u.Speciality)
                .FirstOrDefault(U => U.Id == UserId && U.IsDeleted == false);
            
            return userDb;
        }

        public async Task<bool> HasBalanceAsync(string userId, decimal value)
        {
            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);
            return user?.Balance >= value;
        }
        public ActionOutcome UpdateProfile(userProfileEdit profileEdit, Actor actor)
        {
            // S4: the form Id is not trusted. Only the signed-in user may edit, and only themselves.
            if (!actor.Is(profileEdit.Id))
            {
                return ActionOutcome.Forbidden();
            }

            ApplicationUser user = GetById(actor.UserId!);
            if (user == null)
            {
                return ActionOutcome.NotFound();
            }

            // Another account must not be able to take over this e-mail (login looks users up by e-mail).
            if (!string.Equals(user.Email, profileEdit.Email, StringComparison.OrdinalIgnoreCase) &&
                _dbContext.Users.Any(u => u.Id != user.Id && !u.IsDeleted && u.Email == profileEdit.Email))
            {
                return ActionOutcome.Failure();
            }

            {
                string imageUrl = user.ProfileImage;
                if (profileEdit.ImageFile != null)
                {
                    imageUrl = _fileService.UploadImage(profileEdit.ImageFile, "users");
                }

                user.ArName = profileEdit.ArName;
                user.EnName = profileEdit.EnName;
                user.Email = profileEdit.Email;
                user.DateofBirth = profileEdit.Birthday;
                user.PhoneNumber = profileEdit.PhoneNumber;
                user.CityId = profileEdit.CityId;
                user.CountryId = profileEdit.countryId;
                user.FacultyId = profileEdit.facultyId;
                user.ProfileImage = imageUrl;
                user.Summary = profileEdit.Summery;
                user.UniversityId = profileEdit.univercityId;
                 _unitOfWork.SaveChanges();
                return ActionOutcome.Success();
            }
        }

        public List<SpacificData> GetFaculties()
        {
            return _dbContext.Faculties.Select(F=>new SpacificData() { Id=F.Id , Name=F.ArFacultyName}).ToList();
        }

        public List<SpacificData> GetCities()
        {
            return _dbContext.cities.Select(c => new SpacificData() { Id = c.Id, Name = c.ArCityName }).ToList();

        }

        public List<SpacificData> GetUniversities()
        {
            return _dbContext.universities.Select(u => new SpacificData() { Id = u.Id, Name = u.ArUniversityName }).ToList();

        }

        public List<SpacificData> GetSpecialities()
        {
            return _dbContext.specialities.Select(s => new SpacificData() { Id = s.Id, Name = s.Name }).ToList();
        }

        public List<SpacificData> GetCountries()
        {
            return _dbContext.Countries.Select(c => new SpacificData() { Id = c.Id, Name = c.ArCountryName }).ToList();
        }

        public  async Task<(bool Succeeded, string[] errors)> ChangePassword(Actor actor, string Password, string NewPassword)
        {
            if (!actor.IsSignedIn)
            {
                return (false, null);
            }
            ApplicationUser applicationUser = GetById(actor.UserId!);
            if (applicationUser != null)
            {
                var result = await _userManager.ChangePasswordAsync(applicationUser, Password, NewPassword);
                if (!result.Succeeded)
                {
                    return (false, result.Errors.Select(error=>error.Description).ToArray());
                }
                return (true, null);
            }
            return (false, null);
        }

        public List<UserManagement.User> GetUsers()
        {
            return _userManager.Users.Where(user=>user.IsDeleted==false)
                .Select(user=>new UserManagement.User()
            {
                Id =user.Id ,
                Name=user.ArName,
                Email=user.Email,
                PhoneNumber=user.PhoneNumber

            }).ToList();


        }
        public async Task<ActionOutcome> DeleteAsync(string userId, Actor actor)
        {
            if (!actor.IsAdmin)
            {
                return ActionOutcome.Forbidden();
            }
            if (actor.Is(userId))
            {
                // Deleting yourself would lock the only admin out of the site.
                return ActionOutcome.Failure("لا يمكنك حذف حسابك الشخصي");
            }

            ApplicationUser userdb = GetById(userId);

            if (userdb == null)
            {
                return ActionOutcome.NotFound();
            }
            userdb.IsDeleted = true;
            // Rotating the stamp saves the user (IsDeleted included) and invalidates every cookie of that user.
            var result = await _userManager.UpdateSecurityStampAsync(userdb);
            if (!result.Succeeded)
            {
                _logger.LogError("Soft-deleting user {UserId} failed: {Errors}", userId, string.Join("; ", result.Errors.Select(e => e.Description)));
                return ActionOutcome.Failure();
            }
            return ActionOutcome.Success();
        }

        public async Task<bool> RetriveBalance(string UserId, decimal Value)
        {
            try
            {
                ApplicationUser userdb = GetById(UserId);

                userdb.Balance += Value;
                _dbContext.Users.Update(userdb);
                await _dbContext.SaveChangesAsync(); // Ensure changes are saved
                return true;

            }
            catch(Exception ex)
            {

                return false;
            }




        }
    }
}
