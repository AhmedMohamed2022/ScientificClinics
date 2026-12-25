using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ScientificClinics.Application.ClinicCategoryServices;
using ScientificClinics.Application.Dtos;
using ScientificClinics.Application.FileServices;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Infrastructure;
using static ScientificClinics.Application.Dtos.ClinicCategoryDto;

namespace ScientificClinics.Web.Controllers
{
    // Admin-only management: no page of these controllers is linked from a public page (Home links to Clinic/ClinicsByCategory).
    [Authorize(Roles = "Admin")]
    public class ClinicCategoryController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IClinicCategoryService _clinicCategoryService;
        private readonly IFileService _fileService;
        public ClinicCategoryController(IClinicCategoryService clinicCategoryService,
            ApplicationDbContext context, IFileService fileService)
        {
            _clinicCategoryService= clinicCategoryService;
            _context = context;
            _fileService = fileService;

        }
        // GET: ClinicCategories
        public IActionResult Index(int pageIndex = 1, int pageSize = 5)
        {
            var query = (from q in _context.tblClinicCategory
                         where q.IsDeleted==false
                         select new ClinicCategoryDtoForShow
                         {
                             Id = q.Id,
                             Name = q.Name,
                             Description = q.Description,
                             ImageUrl = q.ImageUrl,
                         }).AsEnumerable();
            var totalCount = query.Count();
            var items = query.Skip((pageIndex - 1) * pageSize)
                                    .Take(pageSize)
                                    .ToList();

            var paginatedList = new PaginatedList<ClinicCategoryDtoForShow>(items, totalCount, pageIndex, pageSize);
            return View(paginatedList);
        }
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public  IActionResult Create(ClinicCategoryDtoForAdd clinicCategory)
        {
            if (ModelState.IsValid)
            {
                 _clinicCategoryService.Create(clinicCategory);
                TempData["Success"] = "تم اضافة البيانات بنجاح";

                return RedirectToAction(nameof(Index));
            }
            return View(clinicCategory);
        }
        // GET: ClinicCategories/Details/5
        public IActionResult Details(int id)
        {
            ClinicCategoryDtoForShow data =  _clinicCategoryService.GetByIdForDetails(id);
            if (data == null)
            {
                return NotFound();
            }

            return View(data);
        }
        // GET: ClinicCategories/Edit/5
        public IActionResult Edit(int id)
        {
            ClinicCategoryDtoForUpdate data =  _clinicCategoryService.GetByIdForEdit(id);
            if (data == null)
            {
                return NotFound();
            }

            return View(data);
        }

        // POST: ClinicCategories/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ClinicCategoryDtoForUpdate clinicCategoryDtoForUpdate)
        {

            if (ModelState.IsValid)
            {
               
                    ClinicCategory existedClinicCategory =
                        _context.tblClinicCategory.Where(c => c.Id == clinicCategoryDtoForUpdate.Id).FirstOrDefault();
                if (existedClinicCategory == null)
                {
                    return NotFound();
                }

                string imageUrl = existedClinicCategory.ImageUrl;
                if (clinicCategoryDtoForUpdate.ImageFile != null)
                {
                    imageUrl = _fileService.UploadImage(clinicCategoryDtoForUpdate.ImageFile, "clinicCategory") ?? imageUrl;
                }

                existedClinicCategory.Name = clinicCategoryDtoForUpdate.Name;
                existedClinicCategory.Description = clinicCategoryDtoForUpdate.Description;
                existedClinicCategory.Name = clinicCategoryDtoForUpdate.Name;
                existedClinicCategory.ImageUrl = imageUrl;
                    
                   
                _context.Update(existedClinicCategory);
                await _context.SaveChangesAsync();

                TempData["Success"] = "تم تحديث البيانات بنجاح";

                return RedirectToAction(nameof(Index));
            }
            return View(clinicCategoryDtoForUpdate);
        }

        // POST: ClinicCategory/Delete (state change: POST only)
        [HttpPost]
        public IActionResult Delete(int id)
        {
            if (_clinicCategoryService.GetByIdForDetails(id) == null)
            {
                return NotFound();
            }

            _clinicCategoryService.Delete(id);
            TempData["Success"] = "تم حذف البيانات بنجاح";

            return RedirectToAction(nameof(Index));
        }
    }
}
