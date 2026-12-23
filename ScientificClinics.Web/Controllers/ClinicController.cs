using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ScientificClinics.Application.ClinicCategoryServices;
using ScientificClinics.Application.ClinicServices;
using ScientificClinics.Application.ClinicSubCategoryService;
using ScientificClinics.Application.Dtos;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Infrastructure;
using System.Linq;
using System.Security.Claims;
using static ScientificClinics.Application.Dtos.ClinicCategoryDto;
using static ScientificClinics.Application.Dtos.ClinicDto;
using static ScientificClinics.Application.Dtos.ClinicSubCategoryDto;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace ScientificClinics.Web.Controllers
{
    public class ClinicController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IClinicCategoryService _clinicCategoryService;
        private readonly IClinicService _clinicService;
        private readonly IClinicSubCategoryService _clinicSubCategoryService;
        public ClinicController(IClinicService clinicService,
            IClinicCategoryService clinicCategoryService,
            ApplicationDbContext context, IClinicSubCategoryService clinicSubCategoryService)
        {
            _clinicService= clinicService;
            _clinicCategoryService= clinicCategoryService;
            _context = context;
            _clinicSubCategoryService = clinicSubCategoryService;
            


        }
        // GET: ClinicCategories
        [Authorize(Roles ="Admin")]
        public IActionResult Index(int pageIndex = 1, int pageSize = 5)
        {
 
            var query = (from q in _context.tblClinic
                         where q.IsDeleted==false 
                         select new ClinicDtoForShow
                         {
                             Id = q.Id,
                             Name = q.Name,
                             Description = q.Description,
                             ImageUrl = q.ImageUrl,
                             isVerified=q.IsVerified,
                             Fees=q.Fees,
                             FeesBeforeDiscount=q.FeesBeforeDiscount
                         }).AsEnumerable();
            var totalCount = query.Count();
            var items = query.Skip((pageIndex - 1) * pageSize)
                                    .Take(pageSize)
                                    .ToList();

            var paginatedList = new PaginatedList<ClinicDtoForShow>(items, totalCount, pageIndex, pageSize);
            return View(paginatedList);
        }
        public IActionResult Get(int pageIndex=1 , int pageSize = 5)
        {
            // Admins do not own clinics: they manage every clinic from the Index page.
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction(nameof(Index));
            }

            string userId = @User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var query = (from q in _context.tblClinic
                         where q.IsDeleted == false && q.ApplicationUserId == userId
                         select new ClinicDtoForShow
                         {
                             Id = q.Id,
                             Name = q.Name,
                             Description = q.Description,
                             ImageUrl = q.ImageUrl,
                             isVerified = q.IsVerified,
                             Fees = q.Fees,
                             FeesBeforeDiscount = q.FeesBeforeDiscount
                         }).AsEnumerable();
            var totalCount = query.Count();
            var items = query.Skip((pageIndex - 1) * pageSize)
                                    .Take(pageSize)
                                    .ToList();

            var paginatedList = new PaginatedList<ClinicDtoForShow>(items, totalCount, pageIndex, pageSize);
            return View(paginatedList);
        }
        
        public IActionResult ClinicsByCategory(int categoryId, int SubCatgoryId = 0, int pageIndex = 1, int pageSize = 5)
        {
            // إعداد الـ ViewBag
            ViewBag.categoryId = categoryId;
            IEnumerable<ClinicSubCategoryDtoForSelect> clinicSubCategory = _clinicSubCategoryService.GetAllForSelectByCatId(categoryId);
            ViewData["clinicSubCategoryLst"] = new SelectList(clinicSubCategory, "Id", "Name");

            // فلترة العيادات بناءً على المدخلات
            var query = _context.tblClinic
                .Where(q => !q.IsDeleted && q.ClinicCategoryId == categoryId && q.IsVerified);

            if (SubCatgoryId > 0)
            {
                query = query.Where(q => q.ClinicSubCategoryId == SubCatgoryId);
            }

            // تحويل النتائج إلى DTO
            var clinicList = query
                .Select(q => new ClinicDtoForShow
                {
                    Id = q.Id,
                    Name = q.Name,
                    Description = q.Description,
                    ImageUrl = q.ImageUrl,
                    Fees = q.Fees,
                    FeesBeforeDiscount = q.FeesBeforeDiscount,
                    ClinicCategoryName = q.ClinicCategory.Name,
                    ClinicSubCategoryName = q.ClinicSubCategory.Name
                });

            // إنشاء قائمة صفحات
            var totalCount = clinicList.Count();
            var items = clinicList
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var paginatedList = new PaginatedList<ClinicDtoForShow>(items, totalCount, pageIndex, pageSize);

            return View(paginatedList);
        }
        [Authorize]
        public IActionResult Create()
        {
            IEnumerable<ClinicCategoryDtoForSelect> clinicCategory = _clinicCategoryService.GetAllForSelect();
            ViewData["clinicCategoryLst"] = new SelectList(clinicCategory, "Id", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public IActionResult Create(ClinicDtoForAdd clinic)
        {
            if (ModelState.IsValid)  
            {
                string userId = @User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                clinic.userId = userId;
                 _clinicService.Create(clinic);
                TempData["Success"] = "تم اضافة البيانات بنجاح";

                return RedirectToAction("Get");
            }
            return View(clinic);
        }
        // GET: ClinicCategories/Details/5
        public IActionResult  Details(int id)
        {
            ClinicDtoForShow data =  _clinicService.GetByIdForDetails(id);
            if (data == null)
            {
                return NotFound();
            }

            return View(data);
        }

        [Authorize]
        public  IActionResult  Edit(int id)
        {
            if (id == 0 )
            {
                return NotFound();
            }
            ClinicDtoForUpdate data =   _clinicService.GetByIdForEdit(id);
            if (data == null)
            {
                return NotFound();
            }
            IEnumerable<ClinicCategoryDtoForSelect> clinicCategory =   _clinicCategoryService.GetAllForSelect();
            IEnumerable<ClinicSubCategoryDtoForSelect>ClinicSubCatgory =  _clinicSubCategoryService.GetAllForSelectByCatId(data.ClinicCategoryId);
            ViewData["clinicCategoryLst"] = new SelectList(clinicCategory, "Id", "Name");
            ViewData["clinicSubCategoryLst"] = new SelectList(ClinicSubCatgory, "Id", "Name");
            return View(data);
        }

        // POST: ClinicCategories/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(ClinicDtoForUpdate clinicDtoForUpdate)
        {
            if (_clinicService.GetById(clinicDtoForUpdate.Id) == null)
            {
                return NotFound();
            }

            IEnumerable<ClinicCategoryDtoForSelect> clinicCategory =   _clinicCategoryService.GetAllForSelect();

            ViewData["clinicCategoryLst"] = new SelectList(clinicCategory, "Id", "Name");
            if (clinicDtoForUpdate.ClinicCategoryId != 0)
            {
                IEnumerable<ClinicSubCategoryDtoForSelect> ClinicSubCatgory =   _clinicSubCategoryService.GetAllForSelectByCatId(clinicDtoForUpdate.ClinicCategoryId);
                ViewData["clinicSubCategoryLst"] = new SelectList(ClinicSubCatgory, "Id", "Name");

            }

            if (ModelState.IsValid)
            {
                try
                {

                     
                      _clinicService.Update(clinicDtoForUpdate);

                    TempData["Success"] = "تم تحديث البيانات بنجاح";

                    return RedirectToAction("Get");
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "عذرا فشل  تحديث البيانات  حاول مرة اخرى";

                    return View(clinicDtoForUpdate);
                }
            }
            return View(clinicDtoForUpdate);
        }

        // POST: Clinic/Delete (state change: POST only; the antiforgery token is validated globally)
        [HttpPost]
        public IActionResult Delete(int id)
        {
            if (_clinicService.GetById(id) == null)
            {
                return NotFound();
            }

             _clinicService.Delete(id);
            TempData["Success"] = "تم حذف البيانات بنجاح";

            return RedirectToAction("Get");
        }

        [HttpGet]
        public IActionResult GetSubCatByMainCatID(int MainCatId)
        {
            IEnumerable<ClinicSubCategoryDtoForSelect> SubCatgories =   _clinicSubCategoryService.GetAllForSelectByCatId(MainCatId);
            return Json(SubCatgories);

        }

        [HttpPost]
        [Authorize(Roles ="Admin")]
        public IActionResult Verified(int id)
        {
          bool result =   _clinicService.Verified(id);
            if (result)
            {
                TempData["Success"] = "تم تحديث البيانات بنجاح";
            }
            else
            {
                // Verified() returns false when the clinic does not exist (it used to report success anyway).
                TempData["Error"] = "عذرا فشل  تحديث البيانات  حاول مرة اخرى";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
