using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ScientificClinics.Application.Dtos;
using ScientificClinics.Application.ClinicSubCategoryService;

using static ScientificClinics.Application.Dtos.ClinicSubCategoryDto;
using System.Linq;
using Microsoft.AspNetCore.Mvc.Rendering;
using static ScientificClinics.Application.Dtos.ClinicCategoryDto;
using ScientificClinics.Application.ClinicCategoryServices;
using System.Drawing.Printing;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Infrastructure;
using ScientificClinics.Application.FileServices;

namespace ScientificClinics.Web.Controllers
{
    // Admin-only management: no page of these controllers is linked from a public page (Home links to Clinic/ClinicsByCategory).
    [Authorize(Roles = "Admin")]
    public class ClinicSubCategoryController : Controller
    {
        private IClinicSubCategoryService _ClinicSubCategoryService;
        private IClinicCategoryService _clinicCategoryService;
        private IFileService _fileService;
         public ClinicSubCategoryController(IClinicSubCategoryService ClinicSubCategoryService,IClinicCategoryService clinicCategoryService
            ,IFileService fileService)
        {
            _ClinicSubCategoryService = ClinicSubCategoryService;
            _clinicCategoryService = clinicCategoryService;
            _fileService = fileService;

        }
       
        public  IActionResult  GetByMainCategoryId(int MainCatId, int pageIndex = 1,int pageSize = 5)
        {
            ViewBag.MainCatgory =  _clinicCategoryService.GetByIdForDetails(MainCatId);
            if (ViewBag.MainCatgory == null)
            {
                return NotFound();
            }
            var query =  _ClinicSubCategoryService.GetAll(P=>P.ClinicCategoryId == MainCatId && P.IsDeleted==false).
                Select(p => new ClinicSubCategoryDtoForShow()
                {
                    Id = p.Id,
                    Name = p.Name,
                    ImageUrl = p.ImageUrl,
                    Description = p.Description,
 
                }).ToList();
            
            var totalCount = query.Count();
            var items = query.Skip((pageIndex - 1) * pageSize)
                                    .Take(pageSize)
                                    .ToList();
            var paginatedList = new PaginatedList<ClinicSubCategoryDtoForShow>(items, totalCount, pageIndex, pageSize);
            return View(paginatedList);
        }
        public async Task<IActionResult> Create(int MainCatId)
        {
            //IEnumerable<ClinicCategoryDtoForSelect> clinicCategory = await _clinicCategoryService.GetAllForSelect();
            //ViewData["clinicCategoryLst"] = new SelectList(clinicCategory, "Id", "Name");
            ClinicSubCategoryDtoForAdd clinicSubCategory = new ClinicSubCategoryDtoForAdd()
            {
                mainCategoryId = MainCatId
            };
            return View(clinicSubCategory);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public  IActionResult Create(ClinicSubCategoryDtoForAdd clinicSubCategory)
        {
            //IEnumerable<ClinicCategoryDtoForSelect> clinicCategory = await _clinicCategoryService.GetAllForSelect();
            //ViewData["clinicCategoryLst"] = new SelectList(clinicCategory, "Id", "Name");
            if (ModelState.IsValid)
            {
                  _ClinicSubCategoryService.Create(clinicSubCategory);
                TempData["Success"] = "تم اضافة البيانات بنجاح";

                return RedirectToAction(nameof(GetByMainCategoryId),new { MainCatId= clinicSubCategory.mainCategoryId});
            }
            return View(clinicSubCategory);
        }
        public IActionResult Edit(int id)
        {
            ClinicSubCategoryDtoForUpdate data =   _ClinicSubCategoryService.GetByIdForEdit(id);
            if (data == null)
            {
                return NotFound();
            }

            return View(data);
        }

        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(ClinicSubCategoryDtoForUpdate clinicCategoryDtoForUpdate)
        {

            if (ModelState.IsValid)
            {

                ClinicSubCategory existedClinicCategory = _ClinicSubCategoryService.GetById(clinicCategoryDtoForUpdate.Id);

                if (existedClinicCategory==null)
                {
                    return NotFound();
                }

                _ClinicSubCategoryService.Update(clinicCategoryDtoForUpdate);
                TempData["Success"] = "تم تحديث البيانات بنجاح";


                return RedirectToAction(nameof(GetByMainCategoryId), new { MainCatId = existedClinicCategory.ClinicCategoryId });
            }
            return View(clinicCategoryDtoForUpdate);
        }
        public IActionResult Details(int id)
        {
            ClinicSubCategoryDtoForShow data =   _ClinicSubCategoryService.GetByIdForDetails(id);
            if (data == null)
            {
                return NotFound();
            }

            return View(data);
        }

        // POST: ClinicSubCategory/Delete (state change: POST only)
        [HttpPost]
        public IActionResult Delete(int id)
        {
            ClinicSubCategory clinicSubCategory=   _ClinicSubCategoryService.GetById(id);
            if (clinicSubCategory == null)
            {
                return NotFound();
            }

              _ClinicSubCategoryService.Delete(id);
            TempData["Success"] = "تم حذف البيانات بنجاح";

            return RedirectToAction(nameof(GetByMainCategoryId), new { MainCatId = clinicSubCategory.ClinicCategoryId });

        }
    }
}

