using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ScientificClinics.Application.ClinicCategoryServices;
using ScientificClinics.Web.Models;
using System.Diagnostics;
using static ScientificClinics.Application.Dtos.ClinicCategoryDto;

namespace ScientificClinics.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IClinicCategoryService _clinicCategoryService;
        public HomeController(ILogger<HomeController> logger,
            IClinicCategoryService clinicCategoryService)
        {
            _logger = logger;
            _clinicCategoryService = clinicCategoryService;
        }

        [AllowAnonymous]
        public IActionResult Index()
       {
            IEnumerable<ClinicCategoryDtoForShow> data =  _clinicCategoryService.GetAll();
            return View(data);
        }

        [AllowAnonymous]
        public IActionResult Privacy()
        {
            return View();
        }

        // Must be public: the exception handler re-runs the pipeline on /Home/Error, and with the default-deny
        // fallback policy an anonymous visitor would otherwise be redirected to the login page instead of seeing the error.
        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
