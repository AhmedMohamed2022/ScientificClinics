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
        public IActionResult Index()
        {
            return View();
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
        public IActionResult Login(string? ReturnUrl)
        {
            Account.loginModel loginModel = new Account.loginModel()
            {
                ReturnUrl = ReturnUrl
            };
            return View();
        }

        //public async Task OnGetAsync(string returnUrl = null, string dal = null)
        //{
        //    if (!string.IsNullOrEmpty(ErrorMessage))
        //    {
        //        ModelState.AddModelError(string.Empty, ErrorMessage);
        //    }

        //    returnUrl ??= Url.Content("~/");

        //    // Clear the existing external cookie to ensure a clean login process
        //    await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

        //    ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

        //    // Check for DAL and handle automatic login
        //    if (!string.IsNullOrEmpty(dal))
        //    {
        //        var result = await HandleDirectAccessLoginAsync(dal);
        //        if (result)
        //        {
        //            // Redirect to the specified return URL or default to the home page
        //            ReturnUrl = returnUrl;
        //            Response.Redirect(returnUrl);
        //        }
        //        else
        //        {
        //            // Optionally handle invalid DAL cases (e.g., show an error message)
        //            ModelState.AddModelError(string.Empty, "Invalid direct access link.");
        //        }
        //    }
        //    ReturnUrl = returnUrl;
        //}

        //private async Task<bool> HandleDirectAccessLoginAsync(string dal)
        //{
        //    var applicationUser = await _userManager.Users.SingleOrDefaultAsync(m => m.DAL == dal && m.DALEnabled == true);

        //    if (applicationUser == null)
        //    {
        //        return false;
        //    }

        //    await _signInManager.SignInAsync(applicationUser, isPersistent: true);
        //    return true;
        //}
        [HttpPost]
        public async Task<IActionResult> Login(Account.loginModel loginModel)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    ApplicationUser userdb = _accountService.GetByEmail(loginModel.Email);
                    if (userdb != null)
                    {
                        var vaild = await _userManager.CheckPasswordAsync(userdb, loginModel.Password);
                        if (vaild)
                        {
                            var result1 = await _signInManager.PasswordSignInAsync(userdb, loginModel.Password, loginModel.isRemmber, false);
                            if (result1.Succeeded)
                            {


                                var isAdmin = await _userManager.IsInRoleAsync(userdb, "Admin");
                                //var isSingIn = _signInManager.IsSignedIn(User);
                                List<Claim> Claims = new List<Claim>();
                                Claims.Add(new Claim("Name", userdb.ArName));
                                Claims.Add(new Claim("image", userdb.ProfileImage));
                                Claims.Add(new Claim(ClaimTypes.Role, isAdmin ? "Admin" : "User"));
                                await _signInManager.SignInWithClaimsAsync(userdb, loginModel.isRemmber, Claims);

                                TempData["Success"] = "تم تسجيل دخولك  بنجاح";


                            
                                if (!string.IsNullOrEmpty(loginModel.ReturnUrl))
                                {
                                    return Redirect(loginModel.ReturnUrl);
                                }
                                return RedirectToAction("Index", "Home");


                            }




                        }

                        }
                    

                }
                catch (Exception ex)
                {
                    TempData["Error"] = "عذرا فشل  تسجيل دخولك  حاول مرة اخرى";

                    return View("Error");
                }


            }
            ModelState.AddModelError("", "البريد الألكترونى او كلمة غير صحيحة");
            TempData["Error"] = "عذرا فشل  تسجيل دخولك  حاول مرة اخرى";

            return View(loginModel);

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

