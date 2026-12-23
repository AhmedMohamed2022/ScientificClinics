using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Org.BouncyCastle.Crypto.Engines;
using ScientificClinics.Application._ِAccountService;
using ScientificClinics.Application.AppointmentScheduleService;
using ScientificClinics.Application.ClinicServices;
using ScientificClinics.Application.Dtos;
using ScientificClinics.Application.EmailService;
using ScientificClinics.Application.FileServices;
using ScientificClinics.Application.Security;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Domain.Interfaces;
using ScientificClinics.Infrastructure;
using ScientificClinics.Infrastructure.Repositories;
using ScientificClinics.Web.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata;
using System.Text;
using System.Threading.Tasks;
using static ScientificClinics.Application.Dtos.ClinicDto;
using static ScientificClinics.Application.Dtos.ClinicReserviationDto;

namespace ScientificClinics.Application.ClinicReservationService
{
    public class ClinicReservationService :GenericRepository<ClinicReservation>, IclinicReservationService
    {
        //private readonly IGenericRepository<ClinicReservation> _ClinicReservationService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IFileService _fileService;
        IAppointmentScheduleService _appointmentScheduleService;
        private readonly ApplicationDbContext _dbContext;
        IEmailService _emailService;
        IClinicService _clinicService;
        IAccountService _accountService;
        private readonly ILogger<ClinicReservationService> _logger;

        public ClinicReservationService(IGenericRepository<ClinicReservation> ClinicReservationService
            , IUnitOfWork unitOfWork, ApplicationDbContext dbContext, IAppointmentScheduleService appointmentScheduleService
            , IFileService fileService,IAccountService accountService, IEmailService emailService, IClinicService clinicService,
            ILogger<ClinicReservationService> logger
          ) :base(dbContext)
        {

            //_ClinicReservationService = ClinicReservationService;
            _unitOfWork = unitOfWork;
            _fileService = fileService;
            _dbContext = dbContext;
            _emailService = emailService;
            _appointmentScheduleService = appointmentScheduleService;
            _clinicService = clinicService;
            _accountService = accountService;
            _logger = logger;
            


        }



        // ---------------------------------------------------------------------------------------------
        // Access control (Phase 2). Every state-changing method takes the Actor and checks it HERE:
        //   Patient  = the user who booked          Provider = the owner of the reservation's clinic
        //   Admin    = the Admin role
        // A method names the roles it allows; anyone else gets Forbidden, a missing reservation gets NotFound,
        // and nothing is changed in either case.
        // ---------------------------------------------------------------------------------------------
        [Flags]
        private enum Role { None = 0, Patient = 1, Provider = 2, Admin = 4 }

        private static Role RoleOf(ClinicReservation reservation, Actor actor)
        {
            Role role = Role.None;
            if (!actor.IsSignedIn)
            {
                return role;
            }
            if (actor.IsAdmin) role |= Role.Admin;
            if (actor.Is(reservation.PatientUserId)) role |= Role.Patient;
            if (reservation.Clinic != null && actor.Is(reservation.Clinic.ApplicationUserId)) role |= Role.Provider;
            return role;
        }

        // Loads the reservation (tracked, with clinic owner and patient) and checks the actor against the allowed roles.
        private (AccessResult Access, ClinicReservation? Reservation) LoadFor(int id, Actor actor, Role allowed)
        {
            ClinicReservation? reservation = _dbContext.clinicReservation
                .Include(R => R.Clinic).ThenInclude(C => C.ApplicationUser)
                .Include(R => R.PatientUser)
                .FirstOrDefault(R => R.Id == id);
            if (reservation == null)
            {
                return (AccessResult.NotFound, null);
            }
            return (RoleOf(reservation, actor) & allowed) != 0
                ? (AccessResult.Ok, reservation)
                : (AccessResult.Forbidden, null);
        }

        public (AccessResult Access, ClinicReservation? Reservation) GetForParticipant(int id, Actor actor) =>
            LoadFor(id, actor, Role.Patient | Role.Provider);

        // D8: a notification e-mail must never block, fail or roll back work that is already saved.
        // The send is awaited so it still happens inside the request, but any failure is only logged.
        private async Task NotifyAsync(string what, int reservationId, Func<Task<string>> send)
        {
            try
            {
                string result = await send();
                if (result != "Success")
                {
                    _logger.LogWarning("Reservation {ReservationId}: the work was saved but the '{What}' e-mail was not sent.", reservationId, what);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Reservation {ReservationId}: the work was saved but sending the '{What}' e-mail threw.", reservationId, what);
            }
        }

        public async Task<bool> Create(ClinicReserviationDto.ClinicReserviationDtoForAdd dto, Actor actor)
        {
            if (!actor.IsSignedIn)
            {
                return false;
            }

            int reservationId = 0;
            try
            {
                // Convert the string to DateTime first
                if (DateTime.TryParse(dto.StartTime, out DateTime dateTime1) && DateTime.TryParse(dto.EndTime, out DateTime dateTime2))
                {
                    // Then convert to TimeOnly
                    TimeOnly StartTime = TimeOnly.FromDateTime(dateTime1);
                    // Then convert to TimeOnly
                    TimeOnly EndTime = TimeOnly.FromDateTime(dateTime2);
                    ClinicReservation Reservation = new ClinicReservation()
                    {
                        ClinicId = dto.ClinicId,
                        FeesConsultationTimeinMinutes = dto.FeesConsultationTimeinMinutes,
                        ConsultationTimeinMinutes = dto.ConsultationTimeinMinutes,
                        PatientUserId = actor.UserId!,   // always the signed-in user, never the posted PatientUserId
                        startTime = StartTime,
                        endTime = EndTime,
                        IsPaid = true,
                        Rating = 0,
                        Rated = false,
                        DayOfWeek= (int)dto.AppointmentDate.DayOfWeek,
                        BookingDate = DateTime.Now,
                        AppointmentDate = dto.AppointmentDate,
                        ClinicReservationStatus = Web.Helpers.ConstentData.ClinicReservationStatus.Pending,
                        ReminderSent = false,

                    };
                    Add(Reservation);
                    _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented
                    reservationId = Reservation.Id;
                }
                else
                {
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Creating a reservation failed.");
                return false;
            }

            // The booking is saved. Telling the provider is best effort (D8).
            if (reservationId != 0)
            {
                await NotifyAsync("new reservation", reservationId, async () =>
                {
                    ClinicReservation clinicReservationdb = getReservation(reservationId);
                    string Link = "https://sclinic.arid.my/ClinicReservation/BookingsOnMyClinics";
                    return await _emailService.NewReservation(clinicReservationdb.Clinic.ApplicationUser.Email, clinicReservationdb.PatientUser.ArName, clinicReservationdb.Clinic.Name,clinicReservationdb.AppointmentDate.ToString("dd-MM-yyyy"),clinicReservationdb.startTime.ToString(),clinicReservationdb.endTime.ToString(),clinicReservationdb.ConsultationTimeinMinutes,Link);
                });
            }

            return true;
        }

        public ClinicReservation getReservation(int Id) {
            ClinicReservation clinicReservationdb  = _dbContext.clinicReservation
                .Include(c => c.Clinic)
                .ThenInclude(c => c.ApplicationUser)
                .Include(c => c.PatientUser)
                .FirstOrDefault(C => C.Id == Id);

            return clinicReservationdb;

        }
        public (AccessResult Access, ClinicReserviationDtoForShow? Data) GetDetails(int id, Actor actor)
        {
            // Shows both parties' phone and e-mail and both complaints: Admin only.
            var (access, clinicReservation) = LoadFor(id, actor, Role.Admin);
            if (access != AccessResult.Ok)
            {
                return (access, null);
            }

            ClinicReserviationDtoForShow clinicReserviationDtoForShow = new ClinicReserviationDtoForShow()
            {
               Id = clinicReservation!.Id,
               ClinicName=clinicReservation.Clinic.Name,
               PatientComplaints=clinicReservation.PatientComplaints,
               ProviderComplaints=clinicReservation.ProviderComplaints,
                FeesConsultationTimeinMinutes=clinicReservation.FeesConsultationTimeinMinutes,
                ConsultationTimeinMinutes=clinicReservation.ConsultationTimeinMinutes,
                AppointmentDate=clinicReservation.AppointmentDate,
                ReservationDate=clinicReservation.BookingDate.ToString("dd-MM-yyyy hh:mm tt"),
                 ClinicReservationStatus=clinicReservation.ClinicReservationStatus.ToString(),
                Requester = clinicReservation.PatientUser.ArName,
                RequesterEmail = clinicReservation.PatientUser.Email,
                RequesterPhone=clinicReservation.PatientUser.PhoneNumber,
                Researcher = clinicReservation.Clinic.ApplicationUser.ArName,
                ResearcherEmail=clinicReservation.Clinic.ApplicationUser.Email,
                ResearcherPhone=clinicReservation.Clinic.ApplicationUser.PhoneNumber
               };
            return (AccessResult.Ok, clinicReserviationDtoForShow);
        }

        public async Task<ActionOutcome> AddComplaintByProvider(int Id, string Complaint, Actor actor)
        {
            var (access, reservation) = LoadFor(Id, actor, Role.Provider);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }

            try
            {
                reservation!.ProviderComplaints = Complaint;
                _unitOfWork.SaveChanges();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Saving the provider complaint for reservation {ReservationId} failed.", Id);
                return ActionOutcome.Failure();
            }

            // Saved. Telling the admin is best effort (D8).
            await NotifyAsync("provider complaint", Id, async () =>
            {
                ApplicationUser? Admin = await _accountService.GetAdminData();
                if (Admin == null)
                {
                    return "Success";
                }
                string Link = $"https://sclinic.arid.my/ClinicReservation/Details/{reservation!.Id}";
                return await _emailService.SendComplaint(Admin.Email, Admin.ArName, reservation.Clinic.ApplicationUser.ArName, reservation.Clinic.ApplicationUser.Email, Complaint, Link);
            });

            return ActionOutcome.Success();
        }

        public async Task<ActionOutcome> AddComplaintByClient(int Id, string Complaint, Actor actor)
        {
            var (access, reservation) = LoadFor(Id, actor, Role.Patient);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }

            try
            {
                reservation!.PatientComplaints = Complaint;
                _unitOfWork.SaveChanges();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Saving the patient complaint for reservation {ReservationId} failed.", Id);
                return ActionOutcome.Failure();
            }

            // Saved. Telling the admin is best effort (D8).
            await NotifyAsync("patient complaint", Id, async () =>
            {
                ApplicationUser? Admin = await _accountService.GetAdminData();
                if (Admin == null)
                {
                    return "Success";
                }
                string Link = $"https://sclinic.arid.my/ClinicReservation/Details/{reservation!.Id}";
                return await _emailService.SendComplaint(Admin.Email, Admin.ArName, reservation.PatientUser.ArName, reservation.PatientUser.Email, Complaint, Link);
            });

            return ActionOutcome.Success();
        }

        // Provider only: adds the meeting link (or channel) to one of the bookings on THEIR clinic.
        public async Task<ActionOutcome> CreateMeeting(int Id, string Link, Actor actor)
        {
            var (access, Reservation) = LoadFor(Id, actor, Role.Provider);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }

            try
            {
                Reservation!.ChannelName = Link;
                _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CreateMeeting failed for reservation {ReservationId}.", Id);
                return ActionOutcome.Failure();
            }

            // The meeting is saved at this point. A notification failure must never block or undo it.
            await NotifyAsync("meeting link", Id, async () =>
            {
                string Link1 = "https://sclinic.arid.my/ClinicReservation/MyBookings";
                return await _emailService.SendEmailTo(Reservation.PatientUser.Email, "ResearcherMsg.html", Reservation.PatientUser.ArName, Reservation.AppointmentDate,
                    Reservation.startTime.ToString(), Reservation.endTime.ToString(), Link, Link1);
            });

            return ActionOutcome.Success();
        }

        // Admin only. Every reservation of every user.
        public List<ClinicReserviationDto.ClinicReserviationDtoForShow> GetAll(Actor actor)
        {
            if (!actor.IsAdmin)
            {
                throw new UnauthorizedAccessException("Only an admin may list every reservation.");
            }

            var query = _dbContext.clinicReservation
                           .Include(c => c.Clinic)
                           .ThenInclude(C=>C.ApplicationUser)
                           .Include(c => c.PatientUser)
                           .OrderByDescending(r => r.Id).AsQueryable();
            
            return query.Select(R => new ClinicReserviationDto.ClinicReserviationDtoForShow()
            {
                Id = R.Id,
                ClinicName = R.Clinic.Name,
                ClinicReservationStatus = R.ClinicReservationStatus.ToString(),
                ConsultationTimeinMinutes = R.ConsultationTimeinMinutes,
                FeesConsultationTimeinMinutes = R.FeesConsultationTimeinMinutes,
                AppointmentDate = R.AppointmentDate,
                ReservationDate = R.BookingDate.ToString("dd-MM-yyyy"),
                Time = $"من {R.startTime} - الى {R.endTime}",
                MeetingLink = R.ChannelName,
                Requester = R.PatientUser.ArName,
                Researcher =R.Clinic.ApplicationUser.ArName,
                Rating=R.Rating!=null ? (int)R.Rating : 0,
                 Note=R.ReviewByPatient,
                 Approved=R.Approved
                  


            }).ToList();
        }

        // Bookings I made as a patient. The user is always the actor (no id parameter that could be swapped).
        public List<ClinicReserviationDto.ClinicReserviationDtoForShow> GetPatientBookings(Actor actor)
        {
            if (!actor.IsSignedIn)
            {
                return new List<ClinicReserviationDto.ClinicReserviationDtoForShow>();
            }
            string patientUserId = actor.UserId!;
            return ProjectForList(_dbContext.clinicReservation.Where(R => R.PatientUserId == patientUserId));
        }

        // Bookings other people made on clinics I own (provider).
        public List<ClinicReserviationDto.ClinicReserviationDtoForShow> GetProviderBookings(Actor actor)
        {
            if (!actor.IsSignedIn)
            {
                return new List<ClinicReserviationDto.ClinicReserviationDtoForShow>();
            }
            string clinicUserId = actor.UserId!;
            return ProjectForList(_dbContext.clinicReservation.Where(R => R.Clinic.ApplicationUserId == clinicUserId));
        }

        private static List<ClinicReserviationDto.ClinicReserviationDtoForShow> ProjectForList(IQueryable<ClinicReservation> source)
        {
            return source
                .OrderByDescending(r => r.Id)
                .Select(R => new ClinicReserviationDto.ClinicReserviationDtoForShow()
            {
                Id= R.Id,
                ClinicName=R.Clinic.Name,
                ClinicReservationStatus= R.ClinicReservationStatus.ToString(),
                ConsultationTimeinMinutes = R.ConsultationTimeinMinutes,
                FeesConsultationTimeinMinutes=R.FeesConsultationTimeinMinutes,
                AppointmentDate=R.AppointmentDate,
                ReservationDate=R.BookingDate.ToString("dd-MM-yyyy"),
                Time=$"من {R.startTime} - الى {R.endTime}",
                MeetingLink=R.ChannelName,
                Requester=R.PatientUser.ArName,
                Rated = R.Rated,
                Approved=R.Approved



            }).ToList();


        }

        public ClinicReservation GetRereservetionByTime(TimeOnly start, TimeOnly end)
        {
            return _dbContext.clinicReservation.FirstOrDefault(R => R.startTime == start && R.endTime == end );
        }
       
        // Provider closes the booking (the patient pays the provider) or Admin closes it for them (Finish1).
        // The e-mails are sent AFTER the commit: a mail failure must not undo the money movement (D8).
        public async Task<ActionOutcome> FinishService(int id, Actor actor)
        {
            var (access, reservation) = LoadFor(id, actor, Role.Provider | Role.Admin);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }
            if (reservation!.ClinicReservationStatus == Web.Helpers.ConstentData.ClinicReservationStatus.Confirmed)
            {
                return ActionOutcome.Success("تم اغلاق الحجز من قبل");
            }

            string patientId = reservation.PatientUserId;
            string providerId = reservation.Clinic.ApplicationUserId!;
            decimal fees = reservation.FeesConsultationTimeinMinutes;
            string clinicName = reservation.Clinic.Name;

            // Start a database transaction
            using var transaction = await _dbContext.Database.BeginTransactionAsync();

            try
            {
                // Step 1: Update reservation status
                reservation.ClinicReservationStatus = Web.Helpers.ConstentData.ClinicReservationStatus.Confirmed;
                await _dbContext.SaveChangesAsync();

                // Step 2: Check if the patient has sufficient balance
                var hasFees = await _accountService.HasBalanceAsync(patientId, fees);
                if (!hasFees)
                {
                    await transaction.RollbackAsync();
                    return ActionOutcome.Failure(); // Insufficient balance
                }

                // Step 3: Deduct balance from the patient
                var deductSuccess = await _accountService.DeductBalance(patientId, fees);
                if (!deductSuccess)
                {
                    await transaction.RollbackAsync();
                    return ActionOutcome.Failure();
                }

                // Step 4: Retrieve balance for the clinic
                var retrieveSuccess = await _accountService.RetriveBalance(providerId, fees);
                if (!retrieveSuccess)
                {
                    await transaction.RollbackAsync();
                    return ActionOutcome.Failure();
                }

                // Commit transaction if all steps succeed
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                // Rollback transaction in case of error
                _logger.LogError(ex, "FinishService failed for reservation {ReservationId}; the transaction was rolled back.", id);
                await transaction.RollbackAsync();
                return ActionOutcome.Failure();
            }

            // Committed. Notifications are best effort (D8).
            await NotifyAsync("balance change", id, () => SendMessageByBalance(patientId, providerId, fees, clinicName).ContinueWith(t => t.Result ? "Success" : "Failed"));
            return ActionOutcome.Success();
        }

        // Admin only ("Finish2"): reverses the payment, money goes from the provider back to the patient.
        public async Task<ActionOutcome> FinishService2(int Id, Actor actor)
        {
            var (access, reservation) = LoadFor(Id, actor, Role.Admin);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }

            string patientId = reservation!.PatientUserId;
            string providerId = reservation.Clinic.ApplicationUserId!;
            decimal fees = reservation.FeesConsultationTimeinMinutes;
            string clinicName = reservation.Clinic.Name;

            using var transaction = await _dbContext.Database.BeginTransactionAsync();

            try
            {
                reservation.ClinicReservationStatus = Web.Helpers.ConstentData.ClinicReservationStatus.Confirmed;
                await _dbContext.SaveChangesAsync();

                // Step 3: Check that the provider has the balance to give back
                var hasFees = await _accountService.HasBalanceAsync(providerId, fees);
                if (!hasFees)
                {
                    await transaction.RollbackAsync();
                    return ActionOutcome.Failure(); // Insufficient balance
                }

                // Step 4: Deduct balance from the provider
                var deductSuccess = await _accountService.DeductBalance(providerId, fees);
                if (!deductSuccess)
                {
                    await transaction.RollbackAsync();
                    return ActionOutcome.Failure();
                }

                // Step 5: Give it to the patient
                var retrieveSuccess = await _accountService.RetriveBalance(patientId, fees);
                if (!retrieveSuccess)
                {
                    await transaction.RollbackAsync();
                    return ActionOutcome.Failure();
                }

                // Commit transaction if all steps succeed
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                // Rollback transaction in case of error
                _logger.LogError(ex, "FinishService2 failed for reservation {ReservationId}; the transaction was rolled back.", Id);
                await transaction.RollbackAsync();
                return ActionOutcome.Failure();
            }

            // Committed. Notifications are best effort (D8).
            await NotifyAsync("balance change", Id, () => SendMessageByBalance(providerId, patientId, fees, clinicName).ContinueWith(t => t.Result ? "Success" : "Failed"));
            return ActionOutcome.Success();
        }

        public async Task<bool> SendMessageByBalance(string TransformerId,string RecipientId,decimal value, string ClinicName)
        {
            ApplicationUser Transformer = _accountService.GetById(TransformerId);
            ApplicationUser Recipient = _accountService.GetById(RecipientId);
             var messageToTransformer =await _emailService.FinishService(Transformer.Email, "DeductBalance.html", "اشعار بخصم الرصيد",Transformer.ArName,value,(decimal)Transformer.Balance,ClinicName);
            if (messageToTransformer != "Success")
            {
                return false;
            }
            var messageToRecipient= await _emailService.FinishService(Recipient.Email, "AddBalance.html", "اشعار بأيداع رصيد", Recipient.ArName, value, (decimal)Recipient.Balance, ClinicName);
            if (messageToRecipient != "Success")
            {
                return false;
            }
            return true;
        }

        // Patient only: only the user who booked may rate it.
        public ActionOutcome PatientReview(int Id, int Rating, string Review, Actor actor)
        {
            var (access, Reservation) = LoadFor(Id, actor, Role.Patient);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }

            try
            {
                Reservation!.Rating = Rating;
                Reservation.ReviewByPatient = Review;
                Reservation.Rated = true;
                _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented
                return ActionOutcome.Success();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Saving the review for reservation {ReservationId} failed.", Id);
                return ActionOutcome.Failure();
            }
        }

        public ClinicReserviationDto.AppointmentAvailable DivideTime(string startTimeString, string endTimeString, int interval)
        {
            List<AppointmentAvailable> appointmentAvailables = new List<AppointmentAvailable>();
            // Parse the start and end times
            TimeSpan startTime = TimeSpan.Parse(startTimeString);
            TimeSpan endTime = TimeSpan.Parse(endTimeString);

            TimeSpan currentTime = startTime;

            // Loop until currentTime reaches the endTime
            if (currentTime < endTime)
            {
                TimeSpan nextTime = currentTime.Add(TimeSpan.FromMinutes(interval));

                TimeOnly startOnly = TimeOnly.FromTimeSpan(currentTime);
                TimeOnly endOnly = TimeOnly.FromTimeSpan(nextTime);

                if ((nextTime <= endTime))
                {
                    appointmentAvailables.Add(new AppointmentAvailable()
                    {
                        start = startOnly.ToString("hh:mm tt"),
                        end = endOnly.ToString("hh:mm tt"),

                    });
                }

                // Move to the next time slot
                currentTime = nextTime;
            }
            return appointmentAvailables.FirstOrDefault();
        }
        public int GetNewReservation(string userId)
        {
            return _dbContext.clinicReservation.Include(R=>R.Clinic).Where(R => R.Approved == null &&R.ClinicReservationStatus!=ConstentData.ClinicReservationStatus.Cancelled && R.Clinic.ApplicationUserId==userId).Count();
        }


        public ClinicReserviationDto.AppointmentAvailable GetInterval(int clinicId, DateOnly date, int interval)
        {
            List<string> days = ["الأحد", "الأثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت"];

            string getDay = days[(int)date.DayOfWeek];
            AppointmentSchedule schedule = _appointmentScheduleService.GetByClinicID(clinicId, getDay);
            ClinicReservation LastReservation = GetLastReservationsByClinicId(clinicId, date.DayOfWeek);
            AppointmentAvailable CurrentappointmentAvailable = new AppointmentAvailable();
            if (LastReservation != null)
            {

                CurrentappointmentAvailable =  DivideTime(LastReservation.endTime.ToString("HH:mm"), schedule.to.ToString("HH:mm"), interval);
            }
            else
            {
                CurrentappointmentAvailable= DivideTime(schedule.from.ToString("HH:mm"), schedule.to.ToString("HH:mm"), interval);

            }
            if (CurrentappointmentAvailable != null)
            {
                CurrentappointmentAvailable.Day = getDay;
                CurrentappointmentAvailable.Date = date.ToString();
                return CurrentappointmentAvailable;
            }
            
            return null;
        }

        public bool IsReserved(TimeOnly start, TimeOnly end)
        {
            return GetRereservetionByTime(start, end) != null ? true : false;
        }

        public  override ClinicReservation GetById(int id)
        {
            return  _dbContext.clinicReservation.Include(R=>R.Clinic).Include(R=>R.PatientUser).FirstOrDefault(R=>R.Id == id);
        }

        public string FormatTime(TimeSpan time)
        {
            return time.ToString(@"hh\:mm");
        }


        public int CalcMiSeconds(DateTime Appointmenttime) {

            DateTime CurrentTime = DateTime.Now;
            var timeUntilMeeting = Appointmenttime.AddHours(-24) - CurrentTime;

            int secondsUntilMeeting = (int)timeUntilMeeting.TotalSeconds;

            if (secondsUntilMeeting > 0)
            {
                return secondsUntilMeeting;

            }

            return 0;

        }

        // Admin only until Phase 3 replaces it. This used to be callable by anyone and marked a booking
        // "Confirmed" without moving any money.
        public ActionOutcome LeaveMeeting(int id, int TakenTime, Actor actor)
        {
            var (access, Reservation) = LoadFor(id, actor, Role.Admin);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }

            try
            {
                Reservation!.ClinicReservationStatus = Web.Helpers.ConstentData.ClinicReservationStatus.Confirmed;
                _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented
                return ActionOutcome.Success();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "LeaveMeeting failed for reservation {ReservationId}.", id);
                return ActionOutcome.Failure();
            }
        }

        // Patient or provider of the reservation (Cancel1) or Admin (Cancel2).
        // A patient/provider may cancel only within 48 hours of booking (Admin is not limited). N15 changes the basis in Phase 3.
        public async Task<ActionOutcome> Cancel(int Id, Actor actor)
        {
            var (access, Reservation) = LoadFor(Id, actor, Role.Patient | Role.Provider | Role.Admin);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }

            if (!actor.IsAdmin)
            {
                TimeSpan difference = DateTime.Now - Reservation!.BookingDate;
                if (difference.TotalHours > 48)
                {
                    return ActionOutcome.Failure("الحجز تجاوز 48 ساعة");
                }
            }

            try
            {
                Reservation!.ClinicReservationStatus = Web.Helpers.ConstentData.ClinicReservationStatus.Cancelled;
                _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented
                return ActionOutcome.Success();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Cancel failed for reservation {ReservationId}.", Id);
                return ActionOutcome.Failure("عذرا حدثت مشكلة اثناء الغاء الحجز");
            }
        }

        // Provider only: accept or reject a booking on THEIR clinic.
        public async Task<ActionOutcome> Approved(int Id, bool Approved, Actor actor)
        {
            var (access, Reservation) = LoadFor(Id, actor, Role.Provider);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }

            try
            {
                Reservation!.Approved = Approved;
                if (Approved == false)
                {
                    Reservation.ClinicReservationStatus = Web.Helpers.ConstentData.ClinicReservationStatus.Cancelled;
                }
                _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Approving reservation {ReservationId} failed.", Id);
                return ActionOutcome.Failure();
            }

            // Saved. Telling the patient is best effort (D8).
            await NotifyAsync("approval", Id, async () =>
            {
                string Msg = Approved
                    ? $" تم المواقفة على الحجز  الخاص بك بواسطة {Reservation!.Clinic.ApplicationUser.ArName} فى العياد ة  {Reservation.Clinic.Name}"
                    : $" تم رفض  الحجز  الخاص بك بواسطة {Reservation!.Clinic.ApplicationUser.ArName} فى العياد ة  {Reservation.Clinic.Name}";
                return await _emailService.SendEmail(Reservation.PatientUser.Email, "temp3.html", Reservation.PatientUser.ArName, Msg, "حجز جديد");
            });

            return ActionOutcome.Success();
        }

        public ClinicReservation GetLastReservationsByClinicId(int ClinicId, DayOfWeek day)
        {
             
                var Cancelled = ConstentData.ClinicReservationStatus.Cancelled;


                return _dbContext.clinicReservation.OrderBy(R => R.Id).LastOrDefault(R => (R.ClinicId == ClinicId && R.DayOfWeek == (int)day && R.ClinicReservationStatus != Cancelled));
            }


        



        }
    }
