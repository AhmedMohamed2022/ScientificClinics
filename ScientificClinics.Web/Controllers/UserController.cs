using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ScientificClinics.Application.Dtos;
using static ScientificClinics.Application.Dtos.ClinicDto;
using static ScientificClinics.Application.Dtos.UserManagement;
using System.Drawing.Printing;
using ScientificClinics.Application._ِAccountService;
using Microsoft.AspNetCore.Identity;
using ScientificClinics.Domain.Entities;
using System.Data;
using System.Security.Claims;
using ScientificClinics.Web.Security;

namespace ScientificClinics.Web.Controllers
{
    [Authorize(Roles ="Admin")]
    public class UserController : Controller
    {
        IAccountService _accountService;
        UserManager<ApplicationUser> _userManager;
        public UserController(IAccountService accountService, UserManager<ApplicationUser> userManager) {

            _accountService = accountService;
            _userManager = userManager;
        
        }
        
        public IActionResult Index(int pageIndex=1 ,int pageSize=10)
        {
            var query = _accountService.GetUsers();
            var totalCount = query.Count();
            var items = query.Skip((pageIndex - 1) * pageSize)
                                    .Take(pageSize)
                                    .ToList();

            var paginatedList = new PaginatedList<UserManagement.User>(items, totalCount, pageIndex, pageSize);
            return View(paginatedList);
         }
        [HttpGet]
        public IActionResult Add()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Add(UserManagement.AddUser addUser)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    ApplicationUser user = new ApplicationUser()
                    {
                        Email = addUser.Email,
                         ArName = addUser.Name,
                        UserName = addUser.Email,
                        IsDeleted = false,
                        ProfileImage = "defult.jfif",

                    };
                    // One transaction for user + role (see AccountService.RegisterAsync).
                    var result = await _accountService.RegisterAsync(user, addUser.Password);
                    if (!result.Succeeded)
                    {
                        TempData["Error"] = "عذرا فشل اضافة المستخدم حاول مرة اخرى";

                        foreach (var error in result.Errors)
                        {
                            ModelState.AddModelError("", error);

                        }
                        return View(addUser);
                    }

                    TempData["Success"] = "تم اضافة  المستخدم  بنجاح";

                     
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "عذرا فشل اضافة المستخدم حاول مرة اخرى";
                    ModelState.AddModelError("", ex.Message);

                }

            }

            return View(addUser);
        }
            

        
        [HttpGet]
        public IActionResult Edit(string userId)
        {
            ApplicationUser userdb = _accountService.GetById(userId);

            if (userdb == null)
            {
                return NotFound();
            }
            UserManagement.EditUser user = new EditUser()
            {
                Id = userdb.Id,
                Name = userdb.ArName,
                Email = userdb.Email,
                 

            };

            return View(user);
        }
        [HttpPost]
        public async Task<IActionResult> Edit(UserManagement.EditUser editUser)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    ApplicationUser userdb = _accountService.GetById(editUser.Id);

                    if (userdb == null)
                    {
                        return NotFound();
                    }

                    
                    userdb.ArName = editUser.Name;
                    userdb.UserName = editUser.Email;
                    userdb.Email = editUser.Email;
                                       
                    if (editUser.Password != null)
                    {
                        if (editUser.ConfirmPassword == null)
                        {
                            ModelState.AddModelError("ConfirmPassword", "قم باعادة ادخال كلمة المرور مرة اخرى");
 
                            return View("Edit", editUser);

                        }
                        if (editUser.Password != editUser.ConfirmPassword)
                        {
                            ModelState.AddModelError("ConfirmPassword", "كلمات المرور غير متطابقة");
 
                            return View("Edit", editUser);

                        }
                        var result = await _userManager.RemovePasswordAsync(userdb);
                        if (!result.Succeeded)
                        {
                            foreach (var error in result.Errors)
                            {
                                ModelState.AddModelError(error.Code, error.Description);

                            }
                            TempData["Error"] = "فشل فى تحديث البيانات حاول مرة اخرى";

                            return View("Edit", editUser);
                        }
                        var result1 = await _userManager.AddPasswordAsync(userdb, editUser.Password);
                        if (!result1.Succeeded)
                        {
                            foreach (var error in result1.Errors)
                            {
                                ModelState.AddModelError(error.Code, error.Description);

                            }
                            TempData["Error"] = "فشل فى تحديث البيانات حاول مرة اخرى";

                            return View("Edit", editUser);
                        }
                    }
                    var result3 = await _userManager.UpdateAsync(userdb);
                    if (!result3.Succeeded)
                    {
                        foreach (var error in result3.Errors)
                        {
                            ModelState.AddModelError(error.Code, error.Description);

                        }
                        TempData["Error"] = "فشل فى تحديث البيانات حاول مرة اخرى";

                        return View("Edit", editUser);
                    }
                    TempData["Success"] = "تم تحديث البيانات بنجاح";

                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "فشل فى تحديث البيانات حاول مرة اخرى";

                    return RedirectToAction("Index");
                }

            }


            return View("Edit", editUser);


        }

        [HttpPost]
        public async Task<IActionResult> Delete(string userId)
        {
            try
            {
                var outcome = await _accountService.DeleteAsync(userId, User.ToActor());
                var denied = this.Denial(outcome);
                if (denied != null)
                {
                    return denied;
                }

                if (outcome.Succeeded)
                {
                    TempData["Success"] = "تم حذف الحساب بنجاح";
                    return RedirectToAction("Index");

                }
                TempData["Error"] = outcome.Message ?? "فشل فى حذف هذا الحساب";
                return RedirectToAction("Index");

            }
            catch (Exception ex)
            {
                TempData["Error"] = "فشل فى حذف هذا الحساب";

            }
            return RedirectToAction("Index");

        }

    }
}
