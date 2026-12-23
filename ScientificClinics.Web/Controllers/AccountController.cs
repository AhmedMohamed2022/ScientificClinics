using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.V4.Pages.Account.Internal;
using Microsoft.AspNetCore.Mvc;
 using ScientificClinics.Application._ِAccountService;
using ScientificClinics.Application.Dtos;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Infrastructure;
using System.Security.Claims;
using static ScientificClinics.Application.Dtos.Account;
using static ScientificClinics.Web.Helpers.StaticUrls;

namespace ScientificClinics.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
         private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IAccountService _accountService;
        private readonly ApplicationDbContext _applicationDb;
         public AccountController(UserManager<ApplicationUser> userManager,
             SignInManager<ApplicationUser> signInManager, IAccountService accountService, ApplicationDbContext dbContext)
        {
            _userManager = userManager;
             _signInManager = signInManager;
            _accountService = accountService;
            _applicationDb = dbContext;
         }
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Register(Account.registerModel registerModel)
        {
            if (!ModelState.IsValid)
            {
                return View(registerModel);
            }

            // Balance is never taken from the form: every new account starts at 0.
            ApplicationUser user = new ApplicationUser()
            {
                Email = registerModel.Email,
                Balance = 0m,
                ArName = registerModel.ArName,
                UserName = registerModel.Email,
                IsDeleted = false,
                ProfileImage = "defult.jfif",
            };

            // User creation and role assignment happen in one transaction (see AccountService.RegisterAsync).
            var result = await _accountService.RegisterAsync(user, registerModel.Password);
            if (!result.Succeeded)
            {
                TempData["Error"] = "عذرا فشل انشاء حسابك  حاول مرة اخرى";
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error);
                }
                return View(registerModel);
            }

            TempData["Success"] = "تم انشاء الحساب  بنجاح";

            List<Claim> Claims = new List<Claim>();
            Claims.Add(new Claim("Name", user.ArName));
            Claims.Add(new Claim("image", user.ProfileImage));

            await _signInManager.SignInWithClaimsAsync(user, false, Claims);

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            // The ReturnUrl added by the cookie middleware must reach the form (it used to be dropped),
            // and only local URLs are accepted.
            var model = new Account.loginModel
            {
                ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null
            };
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Login(Account.loginModel loginModel)
        {
            // Never trust the posted ReturnUrl. ModelState is cleared for it because the hidden input
            // renders from ModelState (the attempted value) before it renders from the model.
            if (!Url.IsLocalUrl(loginModel.ReturnUrl))
            {
                loginModel.ReturnUrl = null;
                ModelState.Remove(nameof(loginModel.ReturnUrl));
            }

            if (!ModelState.IsValid)
            {
                return View(loginModel);
            }

            ApplicationUser? userdb = _accountService.GetByEmail(loginModel.Email);
            if (userdb != null)
            {
                // Checks the password and applies lockout (counts failures, locks after 5) but does NOT sign in.
                var check = await _signInManager.CheckPasswordSignInAsync(userdb, loginModel.Password, lockoutOnFailure: true);
                if (check.Succeeded)
                {
                    // Exactly one sign-in. The role claims come from Identity's claims factory.
                    var claims = new List<Claim>
                    {
                        new Claim("Name", userdb.ArName ?? string.Empty),
                        new Claim("image", userdb.ProfileImage ?? "defult.jfif"),
                    };
                    await _signInManager.SignInWithClaimsAsync(userdb, loginModel.isRemmber, claims);

                    TempData["Success"] = "تم تسجيل دخولك  بنجاح";

                    if (Url.IsLocalUrl(loginModel.ReturnUrl))
                    {
                        return LocalRedirect(loginModel.ReturnUrl!);
                    }
                    return RedirectToAction("Index", "Home");
                }

                if (check.IsLockedOut)
                {
                    ModelState.AddModelError("", "تم قفل الحساب مؤقتا بسبب كثرة المحاولات الخاطئة. حاول مرة اخرى بعد 5 دقائق");
                    TempData["Error"] = "عذرا فشل  تسجيل دخولك  حاول مرة اخرى";
                    return View(loginModel);
                }
            }

            // Same message for "no such user" and "wrong password" so it does not reveal which emails exist.
            ModelState.AddModelError("", "البريد الألكترونى او كلمة غير صحيحة");
            TempData["Error"] = "عذرا فشل  تسجيل دخولك  حاول مرة اخرى";

            return View(loginModel);
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied(string? returnUrl = null)
        {
            // The cookie middleware redirects here when a signed-in user lacks the role for a page.
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");

        }

        //[Authorize]
        public IActionResult Profile(string userId)
        {
 
            ApplicationUser user = _accountService.GetData(userId);
            if (user == null)
            {

                return NotFound();


            }
            UserProfile userData = new UserProfile()
            {
                Id = user.Id,
                ArName = user.ArName,
                EnName = user.EnName,
                Birthday = user.DateofBirth.ToString(),
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Summery = user.Summary,
                Image = user.ProfileImage,
                faculty = user.Faculty?.ArFacultyName,
                univercity = user.University?.ArUniversityName,
                Address = $"{user.Country?.ArCountryName} - {user.City?.ArCityName}"



            };
            return View("Profile",userData);
        }
       
        private void GetViewBagData()
        {
            ViewBag.Countries = _accountService.GetCountries();
            ViewBag.Cities = _accountService.GetCities();
            ViewBag.Faculties = _accountService.GetFaculties();
            ViewBag.University = _accountService.GetUniversities();
            ViewBag.Specialities = _accountService.GetSpecialities();
        }
        
        
        
        [HttpGet]
        [Authorize]
        public IActionResult Edit(string userId)
        {
            ApplicationUser user = _accountService.GetData(userId);
            if (user == null)
            {

                return NotFound();


            }
            GetViewBagData();
            userProfileEdit profileEdit = new userProfileEdit()
            {
                Id = user.Id,
                ArName = user.ArName,
                EnName = user.EnName,
                Birthday = user.DateofBirth,
                CityId = user.CityId,
                univercityId = user.UniversityId,
                countryId = user.CountryId,
                facultyId = user.FacultyId,
                SpeciltyId = user.Faculty?.SpecialityId,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Image = user.ProfileImage,
                Summery = user.Summary


            };
            return View(profileEdit);
        }
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Edit(userProfileEdit  userData)
        {
            GetViewBagData();
            if (ModelState.IsValid)
            {
                ApplicationUser user = _accountService.GetById(userData.Id); 
                bool Result = _accountService.Update(userData);
                if (!Result)
                {
                    TempData["Error"] = "عذرا فشل  تحديث بياناتك  حاول مرة اخرى";
                    return View(userData);


                }
                if (userData.Password!=null && userData.newPassword!=null)
                    {
                        var result =await _accountService.ChangePassword(userData.Id, userData.Password, userData.newPassword);
                        if (!result.Succeeded)
                        {
                            TempData["Error"] = "عذرا فشل  تحديث بياناتك  حاول مرة اخرى";
                        
                        return View(userData);

                    }
                }
                TempData["Success"] = "تم تحديث بياناتك بنجاح";

                return RedirectToAction("Profile", new { userId = userData.Id });
            }
            return View(userData);

        }



    }
}

