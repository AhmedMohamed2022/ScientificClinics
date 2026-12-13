using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Org.BouncyCastle.Crypto.Engines;
using ScientificClinics.Application._ِAccountService;
using ScientificClinics.Application.AppointmentScheduleService;
using ScientificClinics.Application.ClinicServices;
using ScientificClinics.Application.Dtos;
using ScientificClinics.Application.EmailService;
using ScientificClinics.Application.FileServices;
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



        public async Task<bool> Create(ClinicReserviationDto.ClinicReserviationDtoForAdd dto)
        {
            try
            {
                // Convert the string to DateTime first
                if (DateTime.TryParse(dto.StartTime, out DateTime dateTime1) && DateTime.TryParse(dto.EndTime, out DateTime dateTime2))
                {
                    // Then convert to TimeOnly
                    TimeOnly StartTime = TimeOnly.FromDateTime(dateTime1);
                    // Then convert to TimeOnly
                    TimeOnly EndTime = TimeOnly.FromDateTime(dateTime2);
                    string userId = null; //userId;
                    ClinicReservation Reservation = new ClinicReservation()
                    {
                        ClinicId = dto.ClinicId,
                        FeesConsultationTimeinMinutes = dto.FeesConsultationTimeinMinutes,
                        ConsultationTimeinMinutes = dto.ConsultationTimeinMinutes,
                        PatientUserId = dto.PatientUserId,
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
                    if (Reservation.Id != 0)
                    {
                        
                      ClinicReservation clinicReservationdb=  getReservation(Reservation.Id);
                        string Link = "https://sclinic.arid.my/ClinicReservation/Get";
                       var result = await  _emailService.NewReservation(clinicReservationdb.Clinic.ApplicationUser.Email, clinicReservationdb.PatientUser.ArName, clinicReservationdb.Clinic.Name,clinicReservationdb.AppointmentDate.ToString("dd-MM-yyyy"),clinicReservationdb.startTime.ToString(),clinicReservationdb.endTime.ToString(),clinicReservationdb.ConsultationTimeinMinutes,Link);
                        if(result== "Failed")
                        {
                            return false;
                        }


                    }

                    return true;
                }
                return false;

            }
            catch (Exception ex)
            {
                return false;
            }
 
              


            
        }

        public ClinicReservation getReservation(int Id) {
            ClinicReservation clinicReservationdb  = _dbContext.clinicReservation
                .Include(c => c.Clinic)
                .ThenInclude(c => c.ApplicationUser)
                .Include(c => c.PatientUser)
                .FirstOrDefault(C => C.Id == Id);

            return clinicReservationdb;

        }
        public ClinicReserviationDtoForShow GetDetails(int id)
        {
            ClinicReservation clinicReservation = getReservation(id);
            if (clinicReservation != null)
            {
                ClinicReserviationDtoForShow clinicReserviationDtoForShow = new ClinicReserviationDtoForShow()
                {
                   Id = clinicReservation.Id,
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
                return clinicReserviationDtoForShow;

            }

            return null;
        }

        public async Task<bool> AddComplaintByProvider(int Id,string Complaint)
        {
            try
            {
                var Reservation = getReservation(Id);

                if (Reservation != null)
                {

                    Reservation.ProviderComplaints = Complaint;
                    Update(Reservation);
                    _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented

                   ApplicationUser Admin=await _accountService.GetAdminData();
                    if (Admin != null)
                    {
                        string Link = $"https://sclinic.arid.my/ClinicReservation/Details/{Reservation.Id}";

                        var result = await _emailService.SendComplaint(Admin.Email, Admin.ArName, Reservation.Clinic.ApplicationUser.ArName, Reservation.Clinic.ApplicationUser.Email, Complaint, Link);
                       if(result == "Failed")
                        {
                            return false;
                        }
                    }

                    return true;   
                }


                return false;  

            }
            catch (Exception ex)
            {
                return false;

            }
        }
        public async Task<bool> AddComplaintByClient(int Id, string Complaint)
        {
            try
            {
                var Reservation = GetById(Id);

                if (Reservation != null)
                {

                    Reservation.PatientComplaints = Complaint;
                    Update(Reservation);
                    _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented
                    ApplicationUser Admin = await _accountService.GetAdminData();
                    if (Admin != null)
                    {
                        string Link = $"https://sclinic.arid.my/ClinicReservation/Details/{Reservation.Id}";
                        var result = await _emailService.SendComplaint(Admin.Email, Admin.ArName, Reservation.PatientUser.ArName, Reservation.PatientUser.Email, Complaint, Link);
                       if (result == "Failed")
                        {
                            return false;
                        }
                    }

                    return true;
                }


                return false;

            }
            catch (Exception ex)
            {
                return false;

            }
        }

        public async Task<bool> CreateMetting(int Id, string Link)
        {
            try
            {
                var Reservation = _dbContext.clinicReservation.Include(R => R.PatientUser).FirstOrDefault(R => R.Id == Id);
                if (Reservation != null)
                {
                    Reservation.ChannelName = Link;
                    Update(Reservation);
                    _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented

                    // The meeting is saved at this point. A notification failure must never block or undo it.
                    try
                    {
                        string Link1 = "https://sclinic.arid.my/ClinicReservation/Get";
                        string Result = await _emailService.SendEmailTo(Reservation.PatientUser.Email, "ResearcherMsg.html", Reservation.PatientUser.ArName, Reservation.AppointmentDate,
                            Reservation.startTime.ToString(), Reservation.endTime.ToString(), Link, Link1);
                        if (Result != "Success")
                        {
                            _logger.LogWarning("Meeting for reservation {ReservationId} was saved but the patient email was not sent.", Id);
                        }
                    }
                    catch (Exception emailEx)
                    {
                        _logger.LogWarning(emailEx, "Meeting for reservation {ReservationId} was saved but sending the patient email threw.", Id);
                    }

                    return true;
                }
                return false;

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "CreateMetting failed for reservation {ReservationId}.", Id);
                return false;

            }
        }

        public List<ClinicReserviationDto.ClinicReserviationDtoForShow> GetAll()
        {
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

        public List<ClinicReserviationDto.ClinicReserviationDtoForShow> Get(string PatientUserId , string ClinicUserId)
        {
            var query = _dbContext.clinicReservation
                .Include(c=>c.Clinic)
                .Include(c=>c.PatientUser)
                .OrderByDescending(r => r.Id).AsQueryable();
            if (PatientUserId != null)
            {
                query = query.Where(R => R.PatientUserId == PatientUserId);
            }
            else if (ClinicUserId != null)
            {
                query = query.Where(R => R.Clinic.ApplicationUserId == ClinicUserId);

            }
            return query.Select(R => new ClinicReserviationDto.ClinicReserviationDtoForShow()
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
       
        public bool IsResearcher(string userId)
        {
           var result = _dbContext.clinicReservation.Include(C => C.Clinic)
                .Where(c => c.Clinic.ApplicationUserId == userId)
                .Count();

             return (result == 0 ? false : true);
        }

        public async Task<bool> FinishService(int id)
        {
            // Start a database transaction
            using var transaction = await _dbContext.Database.BeginTransactionAsync();

            try
            {
                // Step 1: Fetch Reservation data
                var reservation = await _dbContext.clinicReservation.Include(R => R.Clinic).Include(R => R.PatientUser).FirstOrDefaultAsync(R => R.Id == id);
                if (reservation == null)
                {
                    return false; // Reservation not found
                }

                // Step 2: Update reservation status
                reservation.ClinicReservationStatus = Web.Helpers.ConstentData.ClinicReservationStatus.Confirmed;
                Update(reservation);
                await _dbContext.SaveChangesAsync();

                // Step 3: Check if the patient has sufficient balance
                var hasFees = await _accountService.HasBalanceAsync(reservation.PatientUserId, reservation.FeesConsultationTimeinMinutes);
                if (!hasFees)
                {
                    await transaction.RollbackAsync();
                    return false; // Insufficient balance
                }

                // Step 4: Deduct balance from the patient
                var deductSuccess = await _accountService.DeductBalance(reservation.PatientUserId, reservation.FeesConsultationTimeinMinutes);
                if (!deductSuccess)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                // Step 5: Retrieve balance for the clinic
                var retrieveSuccess = await _accountService.RetriveBalance(reservation.Clinic.ApplicationUserId, reservation.FeesConsultationTimeinMinutes);
                if (!retrieveSuccess)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                // Step 6: Send a notification
                var messageSuccess = await SendMessageByBalance(
                    reservation.PatientUserId,
                    reservation.Clinic.ApplicationUserId,
                    reservation.FeesConsultationTimeinMinutes,
                    reservation.Clinic.Name);

                if (!messageSuccess)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                // Commit transaction if all steps succeed
                await transaction.CommitAsync();
                return true;
            }
            catch (Exception ex)
            {
                // Rollback transaction in case of error
                await transaction.RollbackAsync();
                return false;
            }
        }
       
        public async Task<bool> FinishService2(int Id)
        {
            using var transaction = await _dbContext.Database.BeginTransactionAsync();

            try
            {

                var reservation = await _dbContext.clinicReservation.Include(R => R.Clinic).Include(R => R.PatientUser).FirstOrDefaultAsync(R => R.Id == Id);
                if (reservation == null)
                {
                    return false; // Reservation not found
                }


                reservation.ClinicReservationStatus = Web.Helpers.ConstentData.ClinicReservationStatus.Confirmed;
                Update(reservation);
                await _dbContext.SaveChangesAsync();

                // Step 3: Check if the patient has sufficient balance
                var hasFees = await _accountService.HasBalanceAsync(reservation.Clinic.ApplicationUserId, reservation.FeesConsultationTimeinMinutes);
                if (!hasFees)
                {
                    await transaction.RollbackAsync();
                    return false; // Insufficient balance
                }

                // Step 4: Deduct balance from the patient
                var deductSuccess = await _accountService.DeductBalance(reservation.Clinic.ApplicationUserId, reservation.FeesConsultationTimeinMinutes);
                if (!deductSuccess)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                // Step 5: Retrieve balance for the clinic
                var retrieveSuccess = await _accountService.RetriveBalance(reservation.PatientUserId, reservation.FeesConsultationTimeinMinutes);
                if (!retrieveSuccess)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                var messageSuccess = await SendMessageByBalance(reservation.Clinic.ApplicationUserId, reservation.PatientUserId, reservation.FeesConsultationTimeinMinutes, reservation.Clinic.Name);

                if (!messageSuccess)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                // Commit transaction if all steps succeed
                await transaction.CommitAsync();
                return true;
            }
            catch (Exception ex)
            {
                // Rollback transaction in case of error
                await transaction.RollbackAsync();
                return false;
            }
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

        public void PatientReview(int Id, int Rating, string Review)
        {
            var Reservation = GetById(Id);
            if (Reservation != null)
            {
                Reservation.Rating = Rating;
                Reservation.ReviewByPatient = Review;
                Reservation.Rated = true;
                Update(Reservation);
                _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented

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

        public bool LeaveMeeting(int id, int TakenTime)
        {
            try
            {
                var Reservation = GetById(id);
                if (Reservation != null)
                {
                     Reservation.ClinicReservationStatus = Web.Helpers.ConstentData.ClinicReservationStatus.Confirmed;
                    Update(Reservation);
                    _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented
                    return true;
                }
                return false;
            }
            catch(Exception ex)
            {
                return false;
            }
        }

         public async Task<(bool Successed, string[] Errors)> Cancel(int Id)
        {
            try
            {
                var Reservation = GetById(Id);

                 Reservation.ClinicReservationStatus = Web.Helpers.ConstentData.ClinicReservationStatus.Cancelled;
                        Update(Reservation);
                        _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented
                       return (true,null);
                
 
            }
            catch (Exception ex)
            {
                return (false, new string[] { "عذرا حدثت مشكلة اثناء الغاء الحجز" });

            }
        }

     

        
           

        public async Task<bool> Approved(int Id, bool Approved)
        {
            try
            {
                var Reservation = GetById(Id);
                if (Reservation != null)
                {
                    if (Approved == false)
                    {
                        Reservation.Approved = Approved;
                        Reservation.ClinicReservationStatus = Web.Helpers.ConstentData.ClinicReservationStatus.Cancelled;
                    }
                    else
                    {
                        Reservation.Approved = Approved;

                    }
                    Update(Reservation);
                    _unitOfWork.SaveChanges();// Assuming SaveChangesAsync is implemented
                    //if (Reservation.Approved == true)
                    //{
                    //    var resullt = await _accountService.DeductBalance(Reservation.PatientUserId, Reservation.FeesConsultationTimeinMinutes);
                    //    if (resullt == false)
                    //    {
                    //        return false;
                    //    }
                    //}
                    ClinicReservation clinicReservationdb = getReservation(Reservation.Id);
                    string Msg = "";
                    if (Reservation.Approved == true)
                    {
                         Msg = $" تم المواقفة على الحجز  الخاص بك بواسطة {clinicReservationdb.Clinic.ApplicationUser.ArName} فى العياد ة  {clinicReservationdb.Clinic.Name}";

                    }
                    else
                    {
                         Msg = $" تم رفض  الحجز  الخاص بك بواسطة {clinicReservationdb.Clinic.ApplicationUser.ArName} فى العياد ة  {clinicReservationdb.Clinic.Name}";

                    }


                    var result = await _emailService.SendEmail(clinicReservationdb.PatientUser.Email, "temp3.html", clinicReservationdb.PatientUser.ArName, Msg, "حجز جديد");
                        if (result == "Failed")
                        {
                            return false;
                        }


                    
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public ClinicReservation GetLastReservationsByClinicId(int ClinicId, DayOfWeek day)
        {
             
                var Cancelled = ConstentData.ClinicReservationStatus.Cancelled;


                return _dbContext.clinicReservation.OrderBy(R => R.Id).LastOrDefault(R => (R.ClinicId == ClinicId && R.DayOfWeek == (int)day && R.ClinicReservationStatus != Cancelled));
            }


        



        }
    }
