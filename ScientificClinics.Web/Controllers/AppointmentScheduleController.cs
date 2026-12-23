using Microsoft.AspNetCore.Mvc;
using ScientificClinics.Application.AppointmentScheduleService;
using ScientificClinics.Application.Dtos;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Web.Helpers;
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
            ViewBag.ClinicId = ClinicId;    
            List<AppointmentScheduleForShowDto> schedules = _AppointmentScheduleService
                .GetAll(A => A.ClinicId == ClinicId).Select(A => new AppointmentScheduleForShowDto()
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
                    _AppointmentScheduleService.Create(schedule);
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
           AppointmentSchedule schedule= _AppointmentScheduleService.GetById(id);
            if (schedule == null)
            {
                return NotFound();
            }
            AppointmentScheduleForAddDto appointmentScheduleDto = new AppointmentScheduleForAddDto()
            {
                Id=schedule.Id,
                Day = schedule.day,
                From = schedule.from,
                To = schedule.to,
                ClinicId=schedule.ClinicId
            };
            return View(appointmentScheduleDto);
        }
        [HttpPost]
        public IActionResult Edit(AppointmentScheduleForAddDto schedule)
        {
            if (ModelState.IsValid)
            {
                _AppointmentScheduleService.Update(schedule);
                TempData["Success"] = "تم تحديث البيانات بنجاح";

                return RedirectToAction(nameof(Get), new { ClinicId = schedule.ClinicId });

            }
            return View(schedule);
        }

        // POST: AppointmentSchedule/Delete (state change: POST only)
        [HttpPost]
        public IActionResult Delete(int id)
        {
           AppointmentSchedule  appointmentSchedule = _AppointmentScheduleService.GetById(id);
            if (appointmentSchedule == null)
            {
                return NotFound();
            }

             _AppointmentScheduleService.Delete(id);
            TempData["Success"] = "تم حذف البيانات بنجاح";

            return RedirectToAction(nameof(Get), new { ClinicId = appointmentSchedule.ClinicId });

        }
    }
}
