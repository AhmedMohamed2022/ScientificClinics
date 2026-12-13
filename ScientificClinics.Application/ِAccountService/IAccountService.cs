using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ScientificClinics.Application.Dtos;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Domain.Interfaces;
using static ScientificClinics.Application.Dtos.Account;

namespace ScientificClinics.Application._ِAccountService
{
    public interface IAccountService:IGenericRepository<ApplicationUser>
    {
        public  Task<bool> HasBalanceAsync(string userId, decimal value);

        public Task<bool> DeductBalance(string UserId, decimal Value);
        public Task<bool> RetriveBalance(string UserId, decimal Value);
        public Task<ApplicationUser> GetAdminData();
        public ApplicationUser GetData(string UserId);
        public ApplicationUser GetById (string UserId);
        public ApplicationUser GetByEmail(string UserId);
        public bool Update(userProfileEdit profileEdit);
        public Task<(bool Succeeded, string[] errors)> ChangePassword (string UserId, string Password, string newPassword);
        public List<SpacificData> GetFaculties();
        public List<SpacificData> GetCities();
        public List<SpacificData> GetUniversities();
        public List<SpacificData> GetSpecialities();
        public List<SpacificData> GetCountries();
        public List<UserManagement.User> GetUsers();
        public bool Delete(string userId);

        /// <summary>
        /// Creates the user and assigns its role in ONE transaction: the very first user ever created becomes
        /// "Admin", everyone else "User". Nothing is persisted if any step fails.
        /// </summary>
        public Task<(bool Succeeded, string[] Errors)> RegisterAsync(ApplicationUser user, string password);


    }
}
