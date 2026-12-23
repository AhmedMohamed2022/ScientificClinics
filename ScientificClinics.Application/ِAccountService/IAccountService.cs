using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ScientificClinics.Application.Dtos;
using ScientificClinics.Application.Security;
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
        /// <summary>
        /// Edits the actor's OWN profile. profileEdit.Id must equal the actor's id (otherwise Forbidden); the user is
        /// always taken from the actor, never from the form. Fails (Failure) when the e-mail belongs to another account.
        /// </summary>
        public ActionOutcome UpdateProfile(userProfileEdit profileEdit, Actor actor);
        /// <summary>Changes the actor's own password (the old password is required).</summary>
        public Task<(bool Succeeded, string[] errors)> ChangePassword (Actor actor, string Password, string newPassword);
        public List<SpacificData> GetFaculties();
        public List<SpacificData> GetCities();
        public List<SpacificData> GetUniversities();
        public List<SpacificData> GetSpecialities();
        public List<SpacificData> GetCountries();
        public List<UserManagement.User> GetUsers();
        /// <summary>
        /// Soft-deletes a user. Admin only; an admin cannot delete their own account. The security stamp is rotated so
        /// every cookie the user holds stops being valid (see ActiveUserValidator for the per-request check).
        /// </summary>
        public Task<ActionOutcome> DeleteAsync(string userId, Actor actor);

        /// <summary>
        /// Creates the user and assigns its role in ONE transaction: the very first user ever created becomes
        /// "Admin", everyone else "User". Nothing is persisted if any step fails.
        /// </summary>
        public Task<(bool Succeeded, string[] Errors)> RegisterAsync(ApplicationUser user, string password);


    }
}
