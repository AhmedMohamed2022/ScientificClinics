using Microsoft.AspNetCore.Mvc;
 using ScientificClinics.Application.ClinicReservationService;
using ScientificClinics.Application.Dtos;
 using static ScientificClinics.Application.Dtos.ClinicReserviationDto;
using ScientificClinics.Application.ClinicServices;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using ScientificClinics.Application._ِAccountService;
 using ScientificClinics.Web.AgoraIO.TokenBuilders;
 using ScientificClinics.Domain.Entities;
using ScientificClinics.Application.AppointmentScheduleService;
using ScientificClinics.Web.Models;
using ScientificClinics.Infrastructure;
using ScientificClinics.Web.Security;


namespace ScientificClinics.Web.Controllers
{
    public class ClinicReservationController : Controller
    {
        IclinicReservationService _clinicReservationService;
        IClinicService _clinicService;
        IAccountService _accountService;
        IAppointmentScheduleService _appointmentScheduleService;
        
        public ClinicReservationController(
            IclinicReservationService clinicReservationService, IClinicService clinicService,
            IAccountService accountService,IAppointmentScheduleService appointmentScheduleService)
        {
            _clinicReservationService = clinicReservationService;
            _clinicService = clinicService;
            _accountService = accountService;
            _appointmentScheduleService=appointmentScheduleService;
  

        }
        [Authorize(Roles ="Admin")]
        public IActionResult Index(int pageIndex = 1, int pageSize = 5)
        {

                var query1 = _clinicReservationService.GetAll(User.ToActor()).AsEnumerable();

                var totalCount1 = query1.Count();
                var items1 = query1.Skip((pageIndex - 1) * pageSize)
                                        .Take(pageSize)
                                        .ToList();
                var paginatedList1 = new PaginatedList<ClinicReserviationDtoForShow>(items1, totalCount1, pageIndex, pageSize);

                return View(paginatedList1);
          
        }
        // ---------------------------------------------------------------------------------------------
        // Two explicit pages replace the old Get() that guessed the role with IsResearcher():
        //   MyBookings          : bookings I made as a patient
        //   BookingsOnMyClinics : bookings other people made on clinics I own (provider)
        // Admins have neither: they use Index.
        // ---------------------------------------------------------------------------------------------
        [Authorize]
        public IActionResult MyBookings(int pageIndex = 1, int pageSize = 5)
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction(nameof(Index));
            }

            string userId = @User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var query = _clinicReservationService.GetPatientBookings(User.ToActor());

            var totalCount = query.Count();
            var items = query.Skip((pageIndex - 1) * pageSize)
                                    .Take(pageSize)
                                    .ToList();
            var paginatedList = new PaginatedList<ClinicReserviationDtoForShow>(items, totalCount, pageIndex, pageSize);

            return View("MyBookings", paginatedList);
        }

        [Authorize]
        public IActionResult BookingsOnMyClinics(int pageIndex = 1, int pageSize = 5)
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction(nameof(Index));
            }

            string userId = @User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var query = _clinicReservationService.GetProviderBookings(User.ToActor());

            var totalCount = query.Count();
            var items = query.Skip((pageIndex - 1) * pageSize)
                                    .Take(pageSize)
                                    .ToList();
            var paginatedList = new PaginatedList<ClinicReserviationDtoForShow>(items, totalCount, pageIndex, pageSize);

            return View("BookingsOnMyClinics", paginatedList);
        }

        // Old URL (/ClinicReservation/Get). Kept ONLY so links inside e-mails that were already sent still open
        // something. It can no longer guess the role, so it lands on "my bookings". Remove in Phase 4.
        [HttpGet]
        [Authorize]
        public IActionResult Get()
        {
            return RedirectToAction(nameof(MyBookings));
        }

        // Where to go after an action that both a patient and a provider can use (Cancel1).
        // Only the two known pages are reachable, so this cannot be abused as an open redirect.
        private IActionResult RedirectToBookingsPage(string? returnTo)
        {
            return string.Equals(returnTo, "provider", StringComparison.OrdinalIgnoreCase)
                ? RedirectToAction(nameof(BookingsOnMyClinics))
                : RedirectToAction(nameof(MyBookings));
        }

        [HttpGet]
        [Authorize]
        public IActionResult Create(int clinicId)
        {
            ClinicDto.ClinicDtoForShow ClinicDb =  _clinicService.GetByIdForDetails(clinicId);
            if (ClinicDb == null)
            {
                return NotFound();
            }
            ClinicReserviationDto.ClinicReserviationDtoForAdd model = new ClinicReserviationDto.ClinicReserviationDtoForAdd()
            {
                ClinicId = ClinicDb.Id,
                ClinicFees = ClinicDb.FeesBeforeDiscount != 0 ? ClinicDb.FeesBeforeDiscount : ClinicDb.Fees,
                AllowDays=_appointmentScheduleService.GetDays(clinicId),
            };

            return View(model);
        }

        // Both parties' phone/e-mail and both complaints: Admin only (the only links to it are on the admin list and in the complaint e-mail).
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult Details(int id)
        {
            var (access, reserviationDtoForShow) = _clinicReservationService.GetDetails(id, User.ToActor());
            var denied = this.Denial(access);
            if (denied != null)
            {
                return denied;
            }
            return View("Details", reserviationDtoForShow);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Create(ClinicReserviationDto.ClinicReserviationDtoForAdd dto)
        {
            dto.AllowDays = _appointmentScheduleService.GetDays(dto.ClinicId);

            if (ModelState.IsValid)
            {

                try
                {
                    string userId = @User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                    
                   
                       bool result = await _accountService.HasBalanceAsync(userId, dto.FeesConsultationTimeinMinutes);
                        if (!result)
                        {
                            TempData["Error"] = "عذرا لا يوجد لديك رصيد كافى فى حسابك";
                            ViewBag.Times = _clinicReservationService.GetInterval(dto.ClinicId, dto.AppointmentDate, dto.ConsultationTimeinMinutes);
                            return View(dto);
                        }
                        dto.PatientUserId = userId;

                    
                  var result1= await _clinicReservationService.Create(dto, User.ToActor());
                    if (!result1)
                    {
                        TempData["Error"] = "عذرا لم يتم اضافة البيانات";
                        return RedirectToAction(nameof(MyBookings));
                       
                    }
                    TempData["Success"] = "تم اضافة البيانات بنجاح";
                    return RedirectToAction(nameof(MyBookings));

                }
                catch (Exception ex)
                {
                    TempData["Error"] = "عذرا لم يتم اضافة البيانات";

                    return View(dto);

                }

            }
            return View(dto);
        }

        

        public IActionResult GetInterval(int clinicId, DateOnly date, int interval)
        {
            AppointmentAvailable CurrentTime = _clinicReservationService.GetInterval(clinicId,date,interval);
            
            return Json(CurrentTime);

        }

        // Unused by the UI; marks a booking completed WITHOUT moving money. Admin only until Phase 3 replaces it.
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult Leave(int id ,int TakenTime)
        {
            var outcome = _clinicReservationService.LeaveMeeting(id, TakenTime, User.ToActor());
            var denied = this.Denial(outcome);
            if (denied != null)
            {
                return denied;
            }
            return RedirectToAction(nameof(Index));
        }


        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CreateMeeting(CreateMeeting createMeeting)
        {
            if (ModelState.IsValid)
            {
                var outcome = await _clinicReservationService.CreateMeeting(createMeeting.Id, createMeeting.Link, User.ToActor());
                var denied = this.Denial(outcome);
                if (denied != null)
                {
                    return denied;
                }
                TempData[outcome.Succeeded ? "Success" : "Error"] = outcome.Succeeded ? "تم اضافة البيانات بنجاح" : "عذرا لم يتم اضافة البيانات";
                return RedirectToAction(nameof(BookingsOnMyClinics));
            }
            TempData["Error"] = "يجب أن يكون الرابط عنوانًا صالحًا لاجتماع Zoom أو Agora أو Google Meet.";

            return RedirectToAction(nameof(BookingsOnMyClinics));
        }


        [HttpPost]
        public async Task<IActionResult> ProviderComplaint(ComplaintDto ComplaintDto)
        {
            if (ModelState.IsValid)
            {
                var outcome = await _clinicReservationService.AddComplaintByProvider(ComplaintDto.id, ComplaintDto.complaint, User.ToActor());
                var denied = this.Denial(outcome);
                if (denied != null)
                {
                    return denied;
                }
                if (!outcome.Succeeded)
                {
                    TempData["Error"] = "فشل ارسال المشكلة حاول فى وقت لاحق";


                    return RedirectToAction(nameof(BookingsOnMyClinics));

                }
                TempData["Success"] = "تم ارسال المشكلة الى الأدمن  بنجاح سيتم التواصل معك فى اقرب وقت";
                return RedirectToAction(nameof(BookingsOnMyClinics));

            }
            TempData["Error"] = "ادخل تفاصيل المشكلة المقدمة";
            return RedirectToAction(nameof(BookingsOnMyClinics));


        }
        [HttpPost]
        [AutoValidateAntiforgeryToken]
        [Authorize]
        public async Task<IActionResult> UserComplaint(ComplaintDto ComplaintDto)
        {
            if (ModelState.IsValid)
            {
                var outcome = await _clinicReservationService.AddComplaintByClient(ComplaintDto.id, ComplaintDto.complaint, User.ToActor());
                var denied = this.Denial(outcome);
                if (denied != null)
                {
                    return denied;
                }
                if (!outcome.Succeeded)
                {
                    TempData["Error"] = "فشل ارسال المشكلة حاول فى وقت لاحق";


                    return RedirectToAction(nameof(MyBookings));

                }
                TempData["Success"] = "تم ارسال المشكلة الى الأدمن  بنجاح سيتم التواصل معك فى اقرب وقت";
                return RedirectToAction(nameof(MyBookings));

            }
            TempData["Error"] = "ادخل تفاصيل المشكلة المقدمة";
            return RedirectToAction(nameof(MyBookings));


        }

        // Admin cancels a booking from the admin list.
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Cancel2(int Id)
        {
            var result = await _clinicReservationService.Cancel(Id, User.ToActor());
            var denied = this.Denial(result);
            if (denied != null)
            {
                return denied;
            }
            if (!result.Succeeded)
            {
                TempData["Error"] = result.Message;

                return RedirectToAction(nameof(Index));


            }


            TempData["Success"] = "تم الغاء الحجز  بنجاح";

            return RedirectToAction(nameof(Index));

        }

        // Patient or provider of THIS booking cancels it (the service checks who they are and the 48 h rule).
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Cancel1(int Id, string? returnTo)
        {
            var result = await _clinicReservationService.Cancel(Id, User.ToActor());
            var denied = this.Denial(result);
            if (denied != null)
            {
                return denied;
            }
            if (!result.Succeeded)
            {
                TempData["Error"] = result.Message;

                return RedirectToBookingsPage(returnTo);


            }


            TempData["Success"] = "تم الغاء الحجز  بنجاح";

            return RedirectToBookingsPage(returnTo);

        }
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Approved(int Id,bool approved)
        {
            var result = await _clinicReservationService.Approved(Id, approved, User.ToActor());
            var denied = this.Denial(result);
            if (denied != null)
            {
                return denied;
            }
            if (!result.Succeeded)
            {
                TempData["Error"] = "عذرا فشل تغيير حالة الطلب حاول مرة اخرى";

                return RedirectToAction(nameof(BookingsOnMyClinics));

            }

            TempData["Success"] = "تم تغيير حالة الطلب  بنجاح";

            return RedirectToAction(nameof(BookingsOnMyClinics));



        }



        // The provider closes a booking on their clinic (the service checks they own it).
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Finish(int Id) //finish by researcher
        {
            var outcome = await _clinicReservationService.FinishService(Id, User.ToActor());
            var denied = this.Denial(outcome);
            if (denied != null)
            {
                return denied;
            }
            if (outcome.Succeeded)
            {
                TempData["Success"] = outcome.Message ?? "تم اغلاق الحجز بنجاح";
            }
            else
            {
                TempData["Error"] = outcome.Message ?? "عذرا فشل  اغلاق الحجز حاول مرة اخرى";
            }
            return RedirectToAction(nameof(BookingsOnMyClinics));
        }
        [HttpPost]
        [Authorize(Roles ="Admin")]
        public async  Task<IActionResult> Finish1(int Id)
        {
            var outcome = await _clinicReservationService.FinishService(Id, User.ToActor());
            var denied = this.Denial(outcome);
            if (denied != null)
            {
                return denied;
            }
            if (outcome.Succeeded)
            {
                TempData["Success"] = outcome.Message ?? "تم اغلاق الحجز بنجاح";
            }
            else
            {
                TempData["Error"] = outcome.Message ?? "عذرا فشل  اغلاق الحجز حاول مرة اخرى";
            }
            return RedirectToAction("Index");
        }
        [HttpPost]
        [Authorize(Roles ="Admin")]
        public async Task<IActionResult> Finish2(int Id)//retrive the Balance
        {
            var outcome = await _clinicReservationService.FinishService2(Id, User.ToActor());
            var denied = this.Denial(outcome);
            if (denied != null)
            {
                return denied;
            }
            if (outcome.Succeeded)
            {
                TempData["Success"] = outcome.Message ?? "تم اغلاق الحجز بنجاح";
            }
            else
            {
                TempData["Error"] = outcome.Message ?? "عذرا فشل  اغلاق الحجز حاول مرة اخرى";
            }
            return RedirectToAction("Index");
        }

        // Only the patient of the booking may rate it (the service checks).
        [HttpPost]
        [Authorize]
        public IActionResult Rating (int Id ,int Rating ,string Note)
        {
            if (Id != 0 && Rating != 0)
            {
                var outcome = _clinicReservationService.PatientReview(Id, Rating, Note, User.ToActor());
                var denied = this.Denial(outcome);
                if (denied != null)
                {
                    return denied;
                }
                if (outcome.Succeeded)
                {
                    TempData["Success"] = "تم تقييم الخدمة بنجاح";
                    return RedirectToAction(nameof(MyBookings));
                }
            }
            TempData["Error"] = "عذرا فشل  تقييم الخدمة";

            return RedirectToAction(nameof(MyBookings));
        }







    }

}


