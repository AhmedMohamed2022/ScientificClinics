using Microsoft.AspNetCore.Mvc;
using ScientificClinics.Application.AppointmentScheduleService;
using ScientificClinics.Application.Dtos;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Web.Helpers;
using ScientificClinics.Web.Security;
using static ScientificClinics.Application.Dtos.AppointmentScheduleDto;

namespace ScientificClinics.Web.Controllers
{
    public class AppointmentScheduleController : Controller
    {
        IAppointmentScheduleService _AppointmentScheduleService;
        public AppointmentScheduleController(IAppointmentScheduleService appointmentScheduleService) {
            _AppointmentScheduleService = appointmentScheduleService;
        }
        
        public IActionResult Get(int ClinicId)
        {
            if (ClinicId == 0)
            {
                return NotFound();
            }
            // Clinic owner or Admin only (checked in the service).
            var (access, found) = _AppointmentScheduleService.GetForManagement(ClinicId, User.ToActor());
            var denied = this.Denial(access);
            if (denied != null)
            {
                return denied;
            }
            ViewBag.ClinicId = ClinicId;    
            List<AppointmentScheduleForShowDto> schedules = found.Select(A => new AppointmentScheduleForShowDto()
            {
                Id = A.Id,
                From = A.from,
                To = A.to,
                Day = ConstentData.DayOfWeeks.FirstOrDefault(D => D.id == A.day)?.name
            }).ToList();
            return View(schedules);
        }
        [HttpGet]
        public IActionResult Create(int ClinicId)
        {
            var denied = this.Denial(_AppointmentScheduleService.CanManageClinic(ClinicId, User.ToActor()));
            if (denied != null)
            {
                return denied;
            }
            ViewBag.ClinicId = ClinicId;


            return View();
        }
        [HttpPost]
        public IActionResult Create(AppointmentScheduleForAddDto schedule)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    var created = _AppointmentScheduleService.Create(schedule, User.ToActor());
                    var denied = this.Denial(created);
                    if (denied != null)
                    {
                        return denied;
                    }
                    TempData["Success"] = "تم اضافة البيانات بنجاح";

                    return RedirectToAction(nameof(Get), new { ClinicId = schedule.ClinicId });
                }
                return View(schedule);
            }
            catch(Exception ex)
            {
                TempData["Error"] = "عذرا لم يتم اضافة البيانات";
                return View(schedule);

            }
        }
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var (access, appointmentScheduleDto) = _AppointmentScheduleService.GetForEdit(id, User.ToActor());
            var denied = this.Denial(access);
            if (denied != null)
            {
                return denied;
            }
            return View(appointmentScheduleDto);
        }
        [HttpPost]
        public IActionResult Edit(AppointmentScheduleForAddDto schedule)
        {
            if (ModelState.IsValid)
            {
                var updated = _AppointmentScheduleService.Update(schedule, User.ToActor());
                var denied = this.Denial(updated);
                if (denied != null)
                {
                    return denied;
                }
                TempData["Success"] = "تم تحديث البيانات بنجاح";

                return RedirectToAction(nameof(Get), new { ClinicId = schedule.ClinicId });

            }
            return View(schedule);
        }

        // POST: AppointmentSchedule/Delete (state change: POST only)
        [HttpPost]
        public IActionResult Delete(int id)
        {
            var (outcome, clinicId) = _AppointmentScheduleService.Delete(id, User.ToActor());
            var denied = this.Denial(outcome);
            if (denied != null)
            {
                return denied;
            }
            TempData["Success"] = "تم حذف البيانات بنجاح";

            return RedirectToAction(nameof(Get), new { ClinicId = clinicId });

        }
    }
}
