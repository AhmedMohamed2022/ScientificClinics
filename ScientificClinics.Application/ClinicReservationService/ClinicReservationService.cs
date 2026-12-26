using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ScientificClinics.Application.Options;
using ScientificClinics.Application.Reservations;
using ScientificClinics.Application._ِAccountService;
using ScientificClinics.Application.AgoraTokens;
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
        private readonly ClinicClock _clock;
        private readonly AppOptions _app;
        private readonly IAgoraTokenService _agora;

        public ClinicReservationService(IGenericRepository<ClinicReservation> ClinicReservationService
            , IUnitOfWork unitOfWork, ApplicationDbContext dbContext, IAppointmentScheduleService appointmentScheduleService
            , IFileService fileService,IAccountService accountService, IEmailService emailService, IClinicService clinicService,
            ILogger<ClinicReservationService> logger, ClinicClock clock, IOptions<AppOptions> app, IAgoraTokenService agora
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
            _clock = clock;
            _app = app.Value;
            _agora = agora;
            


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

        // N-B: nothing about money or time is taken from the form. Price and slot are worked out here, the amount is
        // moved to the patient's holding balance and the booking is saved in the same transaction.
        public async Task<ActionOutcome> Create(ClinicReserviationDto.ClinicReserviationDtoForAdd dto, Actor actor)
        {
            if (!actor.IsSignedIn)
            {
                return ActionOutcome.Forbidden();
            }
            int minutes = dto.ConsultationTimeinMinutes;
            if (!Durations.Contains(minutes))
            {
                return ActionOutcome.Failure("مدة الاستشارة غير صحيحة");
            }
            Clinic? clinic = _dbContext.tblClinic.AsNoTracking().FirstOrDefault(c => c.Id == dto.ClinicId);
            if (clinic == null || clinic.IsDeleted)
            {
                return ActionOutcome.NotFound();
            }
            if (!clinic.IsVerified)
            {
                return ActionOutcome.Failure("هذه العيادة غير متاحة للحجز حاليا");
            }
            if (actor.Is(clinic.ApplicationUserId))
            {
                return ActionOutcome.Failure("لا يمكنك الحجز فى عيادتك");
            }
            // Per 30 minutes. FeesBeforeDiscount is, despite its name, the price AFTER discount when it is set.
            decimal rate = Convert.ToDecimal(clinic.FeesBeforeDiscount) != 0m ? Convert.ToDecimal(clinic.FeesBeforeDiscount) : Convert.ToDecimal(clinic.Fees);
            if (rate < 0)
            {
                return ActionOutcome.Failure("سعر العيادة غير صحيح");
            }
            decimal price = Math.Round(minutes / 30m * rate, 2);

            int reservationId;
            try
            {
                await using var transaction = await _dbContext.Database.BeginTransactionAsync();
                // One booking at a time per clinic, so two requests cannot take the same slot.
                string resource = "clinic-booking-" + clinic.Id;
                await _dbContext.Database.ExecuteSqlInterpolatedAsync(
                    $"DECLARE @r int; EXEC @r = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 5000; IF @r < 0 THROW 51000, 'booking lock', 1;");

                var slot = FindSlot(clinic.Id, dto.AppointmentDate, minutes);
                if (slot == null)
                {
                    return ActionOutcome.Failure("لا يوجد موعد متاح فى هذا اليوم");
                }
                if (DateTime.TryParse(dto.StartTime, out DateTime shown) && TimeOnly.FromDateTime(shown) != slot.Value.Start)
                {
                    return ActionOutcome.Failure("هذا الموعد لم يعد متاحا، اختر اليوم مرة اخرى");
                }
                if (!await _dbContext.HoldAsync(actor.UserId!, price))
                {
                    return ActionOutcome.Failure("عذرا لا يوجد لديك رصيد كافى فى حسابك");
                }

                var reservation = new ClinicReservation()
                {
                    ClinicId = clinic.Id,
                    PatientUserId = actor.UserId!,   // always the signed-in user, never the posted PatientUserId
                    ConsultationTimeinMinutes = minutes,
                    FeesConsultationTimeinMinutes = price,
                    startTime = slot.Value.Start,
                    endTime = slot.Value.End,
                    IsPaid = true,
                    MoneyState = MoneyState.Held,
                    Rating = 0,
                    Rated = false,
                    DayOfWeek = (int)dto.AppointmentDate.DayOfWeek,
                    BookingDate = DateTime.Now,
                    AppointmentDate = dto.AppointmentDate,
                    ClinicReservationStatus = ConstentData.ClinicReservationStatus.Pending,
                    ReminderSent = false,
                };
                Add(reservation);
                _unitOfWork.SaveChanges();
                await transaction.CommitAsync();
                reservationId = reservation.Id;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Creating a reservation failed.");
                return ActionOutcome.Failure("عذرا حدث خطأ اثناء الحجز");
            }

            // The booking is saved. Telling the provider is best effort (D8).
            await NotifyAsync("new reservation", reservationId, async () =>
            {
                ClinicReservation saved = getReservation(reservationId);
                string Link = _app.Url("/ClinicReservation/BookingsOnMyClinics");
                return await _emailService.NewReservation(saved.Clinic.ApplicationUser.Email, saved.PatientUser.ArName, saved.Clinic.Name, saved.AppointmentDate.ToString("dd-MM-yyyy"), saved.startTime.ToString(), saved.endTime.ToString(), saved.ConsultationTimeinMinutes, Link);
            });

            return ActionOutcome.Success();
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
                string Link = _app.Url($"/ClinicReservation/Details/{reservation!.Id}");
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
                string Link = _app.Url($"/ClinicReservation/Details/{reservation!.Id}");
                return await _emailService.SendComplaint(Admin.Email, Admin.ArName, reservation.PatientUser.ArName, reservation.PatientUser.Email, Complaint, Link);
            });

            return ActionOutcome.Success();
        }

        // Provider only: an external Zoom / Meet link for one of the bookings on THEIR clinic.
        public async Task<ActionOutcome> CreateMeeting(int Id, string Link, Actor actor)
        {
            var (access, reservation) = LoadFor(Id, actor, Role.Provider);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }
            if (!MeetingLinkPolicy.TryNormalize(Link, out string url))
            {
                return ActionOutcome.Failure("يجب أن يكون الرابط عنوانًا صالحًا لاجتماع Zoom أو Google Meet.");
            }
            if (!ReservationRules.CanSetMeeting(ReservationFacts.Of(reservation!), _clock.Now))
            {
                return ActionOutcome.Failure("لا يمكن تغيير الاجتماع: يجب أن يكون الحجز مقبولا ولم ينته، ولا يتغير الاجتماع المدمج بعد فتح غرفته");
            }

            try
            {
                reservation!.MeetingProvider = MeetingProvider.External;
                reservation.MeetingUrl = url;
                reservation.AgoraChannel = null;
                var attendance = _dbContext.Meetings.FirstOrDefault(m => m.ReservationId == Id);
                if (attendance != null) _dbContext.Meetings.Remove(attendance);
                _unitOfWork.SaveChanges();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CreateMeeting failed for reservation {ReservationId}.", Id);
                return ActionOutcome.Failure();
            }

            await NotifyMeetingAsync(reservation!, url);
            return ActionOutcome.Success();
        }

        // Provider only: use the built-in (Agora) room for this booking.
        public async Task<ActionOutcome> UseAgora(int Id, Actor actor)
        {
            var (access, reservation) = LoadFor(Id, actor, Role.Provider);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }
            if (!_agora.IsConfigured)
            {
                return ActionOutcome.Failure("الاجتماع المدمج غير مفعل حاليا");
            }
            if (reservation!.MeetingProvider == MeetingProvider.Agora && ReservationRules.IsAccepted(ReservationFacts.Of(reservation)))
            {
                return ActionOutcome.Success();
            }
            ReservationFacts facts = ReservationFacts.Of(reservation);
            DateTime now = _clock.Now;
            if (!ReservationRules.CanSetMeeting(facts, now) || now >= ClinicClock.EndOf(facts.Date, facts.Start, facts.End))
            {
                return ActionOutcome.Failure("يمكن تفعيل الاجتماع المدمج بعد قبول الحجز وقبل انتهاء موعده");
            }

            try
            {
                reservation.MeetingProvider = MeetingProvider.Agora;
                reservation.MeetingUrl = null;
                reservation.AgoraChannel = $"sc-{Id}-{Guid.NewGuid():N}";
                if (!_dbContext.Meetings.Any(m => m.ReservationId == Id))
                {
                    _dbContext.Meetings.Add(new Meeting { ReservationId = Id });
                }
                _unitOfWork.SaveChanges();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "UseAgora failed for reservation {ReservationId}.", Id);
                return ActionOutcome.Failure();
            }

            await NotifyMeetingAsync(reservation, _app.Url($"/Meeting/Room/{Id}"));
            return ActionOutcome.Success();
        }

        // Saved already. A notification failure must never block or undo it (D8).
        private Task NotifyMeetingAsync(ClinicReservation reservation, string link) =>
            NotifyAsync("meeting link", reservation.Id, () => _emailService.SendEmailTo(reservation.PatientUser.Email, "ResearcherMsg.html",
                reservation.PatientUser.ArName, reservation.AppointmentDate, reservation.startTime.ToString(), reservation.endTime.ToString(),
                link, _app.Url("/ClinicReservation/MyBookings")));

        // What the room page may show. Patient or provider of this booking only (not even an admin).
        public (AccessResult Access, MeetingRoom? Room) GetRoom(int id, Actor actor)
        {
            var (access, reservation) = LoadFor(id, actor, Role.Patient | Role.Provider);
            if (access != AccessResult.Ok)
            {
                return (access, null);
            }

            bool isProvider = RoleOf(reservation!, actor).HasFlag(Role.Provider);
            ReservationFacts facts = ReservationFacts.Of(reservation!);
            DateTime now = _clock.Now;
            DateTime opens = ReservationRules.RoomOpensAt(facts);
            DateTime closes = ReservationRules.RoomClosesAt(facts);
            RoomState state =
                !ReservationRules.IsAccepted(facts) || reservation!.MeetingProvider != MeetingProvider.Agora || reservation.AgoraChannel == null ? RoomState.NotAvailable
                : now < opens ? RoomState.TooEarly
                : now >= closes ? RoomState.Closed
                : RoomState.Open;

            return (AccessResult.Ok, new MeetingRoom(
                id, state, isProvider, reservation!.Clinic.Name, reservation.AgoraChannel ?? "",
                isProvider ? MeetingRoom.ProviderUid : MeetingRoom.PatientUid,
                (int)Math.Max(0, Math.Ceiling((opens - now).TotalSeconds)),
                (int)Math.Max(0, (closes - now).TotalSeconds)));
        }

        // Attendance. Reported by the browser after it entered / left the channel.
        public async Task<ActionOutcome> MarkAttendance(int id, bool joined, Actor actor)
        {
            var (access, room) = GetRoom(id, actor);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }
            if (joined && room!.State != RoomState.Open)
            {
                return ActionOutcome.Failure("غرفة الاجتماع غير مفتوحة");
            }

            try
            {
                DateTime now = _clock.Now;
                if (joined && !_dbContext.Meetings.Any(m => m.ReservationId == id))
                {
                    _dbContext.Meetings.Add(new Meeting { ReservationId = id });
                    _unitOfWork.SaveChanges();
                }
                // Each side updates only its own columns, so two people joining together cannot overwrite each other.
                var row = _dbContext.Meetings.Where(m => m.ReservationId == id);
                if (room!.IsProvider)
                {
                    if (joined)
                        await row.ExecuteUpdateAsync(s => s.SetProperty(m => m.ProviderJoinedAt, m => m.ProviderJoinedAt ?? now).SetProperty(m => m.ProviderLeftAt, (DateTime?)null));
                    else
                        await row.Where(m => m.ProviderJoinedAt != null).ExecuteUpdateAsync(s => s.SetProperty(m => m.ProviderLeftAt, (DateTime?)now));
                }
                else
                {
                    if (joined)
                        await row.ExecuteUpdateAsync(s => s.SetProperty(m => m.PatientJoinedAt, m => m.PatientJoinedAt ?? now).SetProperty(m => m.PatientLeftAt, (DateTime?)null));
                    else
                        await row.Where(m => m.PatientJoinedAt != null).ExecuteUpdateAsync(s => s.SetProperty(m => m.PatientLeftAt, (DateTime?)now));
                }
                return ActionOutcome.Success();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Saving attendance for reservation {ReservationId} failed.", id);
                return ActionOutcome.Failure();
            }
        }

        // Admin only. Every reservation of every user.
        public List<ClinicReserviationDto.ClinicReserviationDtoForShow> GetAll(Actor actor)
        {
            if (!actor.IsAdmin)
            {
                throw new UnauthorizedAccessException("Only an admin may list every reservation.");
            }

            var rows = _dbContext.clinicReservation
                .OrderByDescending(r => r.Id)
                .Select(R => new
                {
                    Row = new ClinicReserviationDto.ClinicReserviationDtoForShow()
                    {
                        Id = R.Id,
                        ClinicName = R.Clinic.Name,
                        ClinicReservationStatus = R.ClinicReservationStatus.ToString(),
                        ConsultationTimeinMinutes = R.ConsultationTimeinMinutes,
                        FeesConsultationTimeinMinutes = R.FeesConsultationTimeinMinutes,
                        AppointmentDate = R.AppointmentDate,
                        ReservationDate = R.BookingDate.ToString("dd-MM-yyyy"),
                        Time = $"من {R.startTime} - الى {R.endTime}",
                        MeetingLink = R.MeetingUrl,
                        Requester = R.PatientUser.ArName,
                        Researcher = R.Clinic.ApplicationUser.ArName,
                        Rating = R.Rating != null ? (int)R.Rating : 0,
                        Note = R.ReviewByPatient,
                        Approved = R.Approved
                    },
                    Facts = new ReservationFacts
                    {
                        Status = R.ClinicReservationStatus, Approved = R.Approved, Money = R.MoneyState, Date = R.AppointmentDate,
                        Start = R.startTime, End = R.endTime, Rated = R.Rated, PatientComplaint = R.PatientComplaints, Meeting = R.MeetingProvider,
                        ProviderAbsent = R.MeetingProvider == MeetingProvider.Agora && _dbContext.Meetings.Any(m => m.ReservationId == R.Id && m.ProviderJoinedAt == null)
                    }
                }).ToList();

            return rows.Select(x =>
            {
                x.Row.IsAgora = x.Facts.Meeting == MeetingProvider.Agora && ReservationRules.IsAccepted(x.Facts);
                x.Row.MeetingLink = x.Facts.Meeting == MeetingProvider.External ? MeetingLinkPolicy.Safe(x.Row.MeetingLink) : null;
                x.Row.CanCancel = ReservationRules.IsOpen(x.Facts);
                x.Row.CanFinish = ReservationRules.AdminCanFinish(x.Facts);
                x.Row.CanRefund = ReservationRules.CanRefund(x.Facts);
                return x.Row;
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
            return ProjectForList(_dbContext.clinicReservation.Where(R => R.PatientUserId == patientUserId), asProvider: false);
        }

        // Bookings other people made on clinics I own (provider).
        public List<ClinicReserviationDto.ClinicReserviationDtoForShow> GetProviderBookings(Actor actor)
        {
            if (!actor.IsSignedIn)
            {
                return new List<ClinicReserviationDto.ClinicReserviationDtoForShow>();
            }
            string clinicUserId = actor.UserId!;
            return ProjectForList(_dbContext.clinicReservation.Where(R => R.Clinic.ApplicationUserId == clinicUserId), asProvider: true);
        }

        private List<ClinicReserviationDto.ClinicReserviationDtoForShow> ProjectForList(IQueryable<ClinicReservation> source, bool asProvider)
        {
            var rows = source
                .OrderByDescending(r => r.Id)
                .Select(R => new
                {
                    Row = new ClinicReserviationDto.ClinicReserviationDtoForShow()
                    {
                        Id = R.Id,
                        ClinicName = R.Clinic.Name,
                        ClinicReservationStatus = R.ClinicReservationStatus.ToString(),
                        ConsultationTimeinMinutes = R.ConsultationTimeinMinutes,
                        FeesConsultationTimeinMinutes = R.FeesConsultationTimeinMinutes,
                        AppointmentDate = R.AppointmentDate,
                        ReservationDate = R.BookingDate.ToString("dd-MM-yyyy"),
                        Time = $"من {R.startTime} - الى {R.endTime}",
                        MeetingLink = R.MeetingUrl,
                        Requester = R.PatientUser.ArName,
                        Rated = R.Rated,
                        Approved = R.Approved
                    },
                    Facts = new ReservationFacts
                    {
                        Status = R.ClinicReservationStatus, Approved = R.Approved, Money = R.MoneyState, Date = R.AppointmentDate,
                        Start = R.startTime, End = R.endTime, Rated = R.Rated, PatientComplaint = R.PatientComplaints, Meeting = R.MeetingProvider,
                        ProviderAbsent = R.MeetingProvider == MeetingProvider.Agora && _dbContext.Meetings.Any(m => m.ReservationId == R.Id && m.ProviderJoinedAt == null)
                    }
                }).ToList();

            DateTime now = _clock.Now;
            return rows.Select(x =>
            {
                x.Row.IsAgora = x.Facts.Meeting == MeetingProvider.Agora && ReservationRules.IsAccepted(x.Facts);
                x.Row.MeetingLink = x.Facts.Meeting == MeetingProvider.External ? MeetingLinkPolicy.Safe(x.Row.MeetingLink) : null;
                x.Row.CanCancel = asProvider ? ReservationRules.ProviderCanCancel(x.Facts, now) : ReservationRules.PatientCanCancel(x.Facts, now);
                x.Row.CanAnswer = asProvider && ReservationRules.CanAnswer(x.Facts, now);
                x.Row.CanFinish = asProvider && ReservationRules.ProviderCanFinish(x.Facts, now);
                x.Row.CanSetLink = asProvider && ReservationRules.CanSetMeeting(x.Facts, now);
                x.Row.CanRate = !asProvider && ReservationRules.CanRate(x.Facts);
                return x.Row;
            }).ToList();
        }

        public ClinicReservation GetRereservetionByTime(TimeOnly start, TimeOnly end)
        {
            return _dbContext.clinicReservation.FirstOrDefault(R => R.startTime == start && R.endTime == end );
        }
       
        // Provider closes an accepted booking after it ended, or Admin closes it (Finish1). The money moves once.
        // The e-mails are sent AFTER the commit: a mail failure must not undo the money movement (D8).
        public async Task<ActionOutcome> FinishService(int id, Actor actor)
        {
            var (access, reservation) = LoadFor(id, actor, Role.Provider | Role.Admin);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }
            if (reservation!.ClinicReservationStatus == ConstentData.ClinicReservationStatus.Confirmed)
            {
                return ActionOutcome.Success("تم اغلاق الحجز من قبل");
            }

            ReservationFacts facts = ReservationFacts.Of(reservation);
            if (!ReservationRules.IsAccepted(facts))
            {
                return ActionOutcome.Failure("لا يمكن اغلاق حجز غير مقبول أو ملغى");
            }
            facts.ProviderAbsent = reservation.MeetingProvider == MeetingProvider.Agora
                && _dbContext.Meetings.Any(m => m.ReservationId == id && m.ProviderJoinedAt == null);
            if (!actor.IsAdmin && !ReservationRules.ProviderCanFinish(facts, _clock.Now))
            {
                return ActionOutcome.Failure(string.IsNullOrEmpty(facts.PatientComplaint)
                    ? "لا يمكن اغلاق الحجز قبل انتهاء موعده، ولا اغلاق اجتماع مدمج لم تدخل غرفته"
                    : "يوجد شكوى من طالب الخدمة، سيقوم الأدمن بمراجعتها");
            }

            string patientId = reservation.PatientUserId;
            string providerId = reservation.Clinic.ApplicationUserId!;
            try
            {
                if (!await _dbContext.CompleteAsync(reservation, providerId, actor.IsAdmin))
                {
                    return ActionOutcome.Failure("تعذر اغلاق الحجز: تأكد من رصيد طالب الخدمة");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "FinishService failed for reservation {ReservationId}; the transaction was rolled back.", id);
                return ActionOutcome.Failure();
            }

            await NotifyAsync("balance change", id, () => SendMessageByBalance(patientId, providerId, reservation.FeesConsultationTimeinMinutes, reservation.Clinic.Name)
                .ContinueWith(t => t.Result ? "Success" : "Failed"));
            return ActionOutcome.Success();
        }

        // Admin only ("Finish2"): refunds a completed, paid booking once.
        public async Task<ActionOutcome> FinishService2(int Id, Actor actor)
        {
            var (access, reservation) = LoadFor(Id, actor, Role.Admin);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }
            if (reservation!.MoneyState == MoneyState.Refunded)
            {
                return ActionOutcome.Success("تم استرجاع الرصيد من قبل");
            }
            if (!ReservationRules.CanRefund(ReservationFacts.Of(reservation)))
            {
                return ActionOutcome.Failure("لا يوجد مبلغ مدفوع لاسترجاعه");
            }

            string patientId = reservation.PatientUserId;
            string providerId = reservation.Clinic.ApplicationUserId!;
            try
            {
                if (!await _dbContext.RefundAsync(reservation, providerId))
                {
                    return ActionOutcome.Failure("تعذر الاسترجاع: رصيد مقدم الخدمة غير كاف");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "FinishService2 failed for reservation {ReservationId}; the transaction was rolled back.", Id);
                return ActionOutcome.Failure();
            }

            await NotifyAsync("balance change", Id, () => SendMessageByBalance(providerId, patientId, reservation.FeesConsultationTimeinMinutes, reservation.Clinic.Name)
                .ContinueWith(t => t.Result ? "Success" : "Failed"));
            return ActionOutcome.Success();
        }

        public async Task<bool> SendMessageByBalance(string TransformerId,string RecipientId,decimal value, string ClinicName)
        {
            ApplicationUser Transformer = _dbContext.Users.AsNoTracking().First(u => u.Id == TransformerId);
            ApplicationUser Recipient = _dbContext.Users.AsNoTracking().First(u => u.Id == RecipientId);
             var messageToTransformer =await _emailService.FinishService(Transformer.Email, "DeductBalance.html", "اشعار بخصم الرصيد",Transformer.ArName,value,Transformer.Balance ?? 0m,ClinicName);
            if (messageToTransformer != "Success")
            {
                return false;
            }
            var messageToRecipient= await _emailService.FinishService(Recipient.Email, "AddBalance.html", "اشعار بأيداع رصيد", Recipient.ArName, value, Recipient.Balance ?? 0m, ClinicName);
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

            if (Rating < 1 || Rating > 5 || !ReservationRules.CanRate(ReservationFacts.Of(Reservation!)))
            {
                return ActionOutcome.Failure("يمكن تقييم الحجز مرة واحدة بعد اغلاقه، من 1 الى 5");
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

        public int GetNewReservation(string userId)
        {
            return _dbContext.clinicReservation.Include(R=>R.Clinic).Where(R => R.Approved == null &&R.ClinicReservationStatus!=ConstentData.ClinicReservationStatus.Cancelled && R.Clinic.ApplicationUserId==userId).Count();
        }


        private static readonly int[] Durations = { 30, 60, 90, 120 };
        private static readonly string[] DayNames = { "الأحد", "الأثنين", "الثلاثاء", "الأربعاء", "الخميس", "الجمعة", "السبت" };

        // The first free slot of that DATE inside the clinic's schedule. The booking page and Create both use it.
        private (TimeOnly Start, TimeOnly End)? FindSlot(int clinicId, DateOnly date, int minutes)
        {
            DateTime now = _clock.Now;
            DateOnly today = DateOnly.FromDateTime(now);
            if (date < today || !Durations.Contains(minutes))
            {
                return null;
            }

            int day = (int)date.DayOfWeek;
            var schedules = _dbContext.appointmentSchedules.AsNoTracking()
                .Where(a => a.ClinicId == clinicId && a.day == day).ToList().OrderBy(a => a.from);
            var taken = _dbContext.clinicReservation.AsNoTracking()
                .Where(r => r.ClinicId == clinicId && r.AppointmentDate == date
                            && r.ClinicReservationStatus != ConstentData.ClinicReservationStatus.Cancelled)
                .Select(r => new { r.startTime, r.endTime }).ToList().OrderBy(r => r.startTime).ToList();

            TimeSpan length = TimeSpan.FromMinutes(minutes);
            foreach (var schedule in schedules)
            {
                TimeSpan start = schedule.from.ToTimeSpan();
                if (date == today)
                {
                    // next half hour after now
                    TimeSpan earliest = TimeSpan.FromMinutes((Math.Floor(now.TimeOfDay.TotalMinutes / 30) + 1) * 30);
                    if (start < earliest) start = earliest;
                }
                foreach (var booked in taken)
                {
                    if (booked.startTime.ToTimeSpan() < start + length && booked.endTime.ToTimeSpan() > start)
                    {
                        start = booked.endTime.ToTimeSpan();
                    }
                }
                if (start + length <= schedule.to.ToTimeSpan())
                {
                    return (TimeOnly.FromTimeSpan(start), TimeOnly.FromTimeSpan(start + length));
                }
            }
            return null;
        }

        public ClinicReserviationDto.AppointmentAvailable GetInterval(int clinicId, DateOnly date, int interval)
        {
            if (!_dbContext.tblClinic.Any(c => c.Id == clinicId && c.IsVerified && !c.IsDeleted))
            {
                return null;
            }
            var slot = FindSlot(clinicId, date, interval);
            if (slot == null)
            {
                return null;
            }
            return new AppointmentAvailable()
            {
                start = slot.Value.Start.ToString("hh:mm tt"),
                end = slot.Value.End.ToString("hh:mm tt"),
                Day = DayNames[(int)date.DayOfWeek],
                Date = date.ToString()
            };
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

        // Patient or provider of the reservation (Cancel1) or Admin (Cancel2). See ReservationRules for the limits.
        public async Task<ActionOutcome> Cancel(int Id, Actor actor)
        {
            var (access, reservation) = LoadFor(Id, actor, Role.Patient | Role.Provider | Role.Admin);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }
            if (reservation!.ClinicReservationStatus == ConstentData.ClinicReservationStatus.Cancelled)
            {
                return ActionOutcome.Success("تم الغاء الحجز من قبل");
            }
            if (reservation.ClinicReservationStatus == ConstentData.ClinicReservationStatus.Confirmed)
            {
                return ActionOutcome.Failure("لا يمكن الغاء حجز تم اغلاقه");
            }

            Role role = RoleOf(reservation, actor);
            ReservationFacts facts = ReservationFacts.Of(reservation);
            DateTime now = _clock.Now;
            bool allowed = role.HasFlag(Role.Admin)
                           || (role.HasFlag(Role.Patient) && ReservationRules.PatientCanCancel(facts, now))
                           || (role.HasFlag(Role.Provider) && ReservationRules.ProviderCanCancel(facts, now));
            if (!allowed)
            {
                return ActionOutcome.Failure(role.HasFlag(Role.Patient)
                    ? "لا يمكن الغاء الحجز المقبول قبل موعده بأقل من 48 ساعة"
                    : "لا يمكن الغاء الحجز بعد بدء موعده");
            }

            try
            {
                return await _dbContext.CancelAsync(reservation, reservation.Approved)
                    ? ActionOutcome.Success()
                    : ActionOutcome.Failure("تغيرت حالة الحجز، حدث الصفحة وحاول مرة اخرى");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Cancel failed for reservation {ReservationId}.", Id);
                return ActionOutcome.Failure("عذرا حدثت مشكلة اثناء الغاء الحجز");
            }
        }

        // Provider only: accept or reject a request on THEIR clinic.
        public async Task<ActionOutcome> Approved(int Id, bool Approved, Actor actor)
        {
            var (access, Reservation) = LoadFor(Id, actor, Role.Provider);
            if (access != AccessResult.Ok)
            {
                return ActionOutcome.FromAccess(access);
            }

            ReservationFacts facts = ReservationFacts.Of(Reservation!);
            bool repeated = Approved
                ? ReservationRules.IsAccepted(facts)
                : facts.Status == ConstentData.ClinicReservationStatus.Cancelled && facts.Approved == false;
            if (repeated)
            {
                return ActionOutcome.Success();
            }
            if (!ReservationRules.CanAnswer(facts, _clock.Now))
            {
                return ActionOutcome.Failure("لا يمكن الرد على هذا الحجز (تم الرد عليه أو ألغى أو بدأ موعده)");
            }

            try
            {
                bool changed = Approved
                    ? await _dbContext.clinicReservation
                        .Where(r => r.Id == Id && r.ClinicReservationStatus == ConstentData.ClinicReservationStatus.Pending && r.Approved == null)
                        .ExecuteUpdateAsync(s => s.SetProperty(r => r.Approved, (bool?)true)) == 1
                    : await _dbContext.CancelAsync(Reservation!, approved: false);
                if (!changed)
                {
                    return ActionOutcome.Failure("تغيرت حالة الحجز، حدث الصفحة وحاول مرة اخرى");
                }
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
    }
}
