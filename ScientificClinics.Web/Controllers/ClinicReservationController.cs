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

                var query1 = _clinicReservationService.GetAll().AsEnumerable();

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

            var query = _clinicReservationService.Get(userId, null);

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

            var query = _clinicReservationService.Get(null, userId);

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

        [HttpGet]
        public IActionResult Details(int id)
        {
            ClinicReserviationDtoForShow reserviationDtoForShow= _clinicReservationService.GetDetails(id);
            if (reserviationDtoForShow == null)
            {
                return NotFound();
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

                    
                  var result1= await _clinicReservationService.Create(dto);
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

        [HttpPost]
        public IActionResult Leave(int id ,int TakenTime)
        {
            _clinicReservationService.LeaveMeeting(id, TakenTime);
            return RedirectToAction(nameof(MyBookings), new { pageIndex=1 });
        }
 
       


        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CreateMeeting(CreateMeeting createMeeting)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    ClinicReservation clinicReservationdb = _clinicReservationService.GetById(createMeeting.Id);
                    if (clinicReservationdb == null)
                    {
                        return NotFound();

                    }

                    var result = await _clinicReservationService.CreateMeeting(createMeeting.Id, createMeeting.Link);
                    if (!result)
                    {
                        TempData["Error"] = "عذرا لم يتم اضافة البيانات";
                        return RedirectToAction(nameof(BookingsOnMyClinics));

                    }
                    TempData["Success"] = "تم اضافة البيانات بنجاح";

                    return RedirectToAction(nameof(BookingsOnMyClinics));
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "عذرا لم يتم اضافة البيانات";
                    return RedirectToAction(nameof(BookingsOnMyClinics));

                }
            }
            TempData["Error"] = "يجب أن يكون الرابط عنوانًا صالحًا لاجتماع Zoom أو Agora أو Google Meet.";

            return RedirectToAction(nameof(BookingsOnMyClinics));
            


           
        }


        [HttpPost]
        public async Task<IActionResult> ProviderComplaint(ComplaintDto ComplaintDto)
        {
            if (ModelState.IsValid)
            {
                var result = await _clinicReservationService.AddComplaintByProvider(ComplaintDto.id, ComplaintDto.complaint);
                if (!result)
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
                var result = await _clinicReservationService.AddComplaintByClient(ComplaintDto.id, ComplaintDto.complaint);
                if (!result)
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
        [HttpPost]
        public async Task<IActionResult> Cancel2(int Id)
        {
            var Reservation = _clinicReservationService.GetById(Id);
            if (Reservation == null)
            {
                return NotFound();

            }

            var result = await _clinicReservationService.Cancel(Id);
            if (!result.Successed)
            {
                TempData["Error"] = result.Errors.FirstOrDefault();

                return RedirectToAction(nameof(Index));


            }


            TempData["Success"] = "تم الغاء الحجز  بنجاح";

            return RedirectToAction(nameof(Index));

        }

        [HttpPost]
        public async Task<IActionResult> Cancel1(int Id, string? returnTo)
        {
            var Reservation = _clinicReservationService.GetById(Id);
            if (Reservation == null)
            {
                return NotFound();

            }
            
                TimeSpan difference = DateTime.Now - Reservation.BookingDate;

                // التحقق مما إذا كان الفرق يتجاوز 48 ساعة
                if (difference.TotalHours > 48)
                {
                    TempData["Error"] = "الحجز تجاوز 48 ساعة";
                    return RedirectToBookingsPage(returnTo);

                }
                
               var result = await _clinicReservationService.Cancel(Id);
                if (!result.Successed)
                {
                    TempData["Error"] = result.Errors.FirstOrDefault();

                    return RedirectToBookingsPage(returnTo);


                }


            TempData["Success"] = "تم الغاء الحجز  بنجاح";

            return RedirectToBookingsPage(returnTo);

        }
        [HttpPost]
        public async Task<IActionResult> Approved(int Id,bool approved)
        {
            var result = await _clinicReservationService.Approved(Id,approved);
            if (!result)
            {
                TempData["Error"] = "عذرا فشل تغيير حالة الطلب حاول مرة اخرى";

                return RedirectToAction(nameof(BookingsOnMyClinics));

            }

            TempData["Success"] = "تم تغيير حالة الطلب  بنجاح";

            return RedirectToAction(nameof(BookingsOnMyClinics));



        }



        [HttpPost]
        public async Task<IActionResult> Finish(int Id) //finish by researcher
        {
            if (ModelState.IsValid)
            {
                try
                {
                   var reservation= _clinicReservationService.GetById(Id);
                    if (reservation.ClinicReservationStatus.ToString() == "Confirmed")
                    {
                        TempData["Success"] = "تم اغلاق الحجز من قبل";

                        return RedirectToAction(nameof(BookingsOnMyClinics));


                    }
                  bool result = await  _clinicReservationService.FinishService(Id);
                    if (result == true)
                    {
                        TempData["Success"] = "تم اغلاق الحجز بنجاح";
                        return RedirectToAction(nameof(BookingsOnMyClinics));
                    }
                    TempData["Error"] = "عذرا فشل  اغلاق الحجز حاول مرة اخرى";

                    return RedirectToAction(nameof(BookingsOnMyClinics));

                }
                catch (Exception ex)
                {
                    TempData["Error"] = "عذرا فشل  اغلاق الحجز حاول مرة اخرى";

                    return RedirectToAction(nameof(BookingsOnMyClinics));

                }

            }
            

            return RedirectToAction(nameof(BookingsOnMyClinics));
        }
        [HttpPost]
        [Authorize(Roles ="Admin")]
        public async  Task<IActionResult> Finish1(int Id)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var reservation = _clinicReservationService.GetById(Id);
                    if (reservation.ClinicReservationStatus.ToString() == "Confirmed")
                    {
                        TempData["Success"] = "تم اغلاق الحجز من قبل";

                        return RedirectToAction("Index");


                    }
                 bool result =  await _clinicReservationService.FinishService(Id);

                    if (result)
                    {
                        TempData["Success"] = "تم اغلاق الحجز بنجاح";
                        return RedirectToAction("Index");
                    }
                    TempData["Error"] = "عذرا فشل  اغلاق الحجز حاول مرة اخرى";

                    return RedirectToAction("Index");

                }
                catch (Exception ex)
                {
                    TempData["Error"] = "عذرا فشل  اغلاق الحجز حاول مرة اخرى";

                    return RedirectToAction("Index");

                }

            }


            return RedirectToAction("Index");
        }
        [HttpPost]
        [Authorize(Roles ="Admin")]
        public async Task<IActionResult> Finish2(int Id)//retrive the Balance
        {
            if (ModelState.IsValid)
            {
                try
                {
                    var reservation = _clinicReservationService.GetById(Id);
                   
                 bool result =  await  _clinicReservationService.FinishService2(Id);

                    if (result)
                    {
                        TempData["Success"] = "تم اغلاق الحجز بنجاح";
                        return RedirectToAction("Index");
                    }
                    TempData["Error"] = "عذرا فشل  اغلاق الحجز حاول مرة اخرى";

                    return RedirectToAction("Index");

                }
                catch (Exception ex)
                {
                    TempData["Error"] = "عذرا فشل  اغلاق الحجز حاول مرة اخرى";

                    return RedirectToAction("Index");

                }

            }


            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult Rating (int Id ,int Rating ,string Note)
        {
            try
            {
                if (Id != 0 && Rating != 0)
                {
                    _clinicReservationService.PatientReview(Id, Rating, Note);
                    TempData["Success"] = "تم تقييم الخدمة بنجاح";
                    return RedirectToAction(nameof(MyBookings));

                }
                TempData["Error"] = "عذرا فشل  تقييم الخدمة";

                return RedirectToAction(nameof(MyBookings));

            }
            catch (Exception ex)
            {
                TempData["Error"] = "عذرا فشل  تقييم الخدمة";

                return RedirectToAction(nameof(MyBookings));
            }
        }







    }

}

