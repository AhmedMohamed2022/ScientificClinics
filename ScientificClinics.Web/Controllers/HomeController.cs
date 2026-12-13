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

        public IActionResult Index()
       {
            IEnumerable<ClinicCategoryDtoForShow> data =  _clinicCategoryService.GetAll();
            return View(data);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
