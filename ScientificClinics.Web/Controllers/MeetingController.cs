using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ScientificClinics.Application.Options;
using ScientificClinics.Application.ClinicReservationService;
using ScientificClinics.Domain.Entities;
using ScientificClinics.Infrastructure;
using ScientificClinics.Web.AgoraIO.TokenBuilders;
using ScientificClinics.Web.Models;
using ScientificClinics.Web.Security;
using System.Security.Claims;

namespace ScientificClinics.Web.Controllers
{
    public class MeetingController : Controller
    {
        ApplicationDbContext _dbContext;
        static List<MeetingData> hosts = new List<MeetingData>();
        // Credentials come from configuration (user-secrets / environment variables), never from source code.
        private readonly AgoraOptions _agora;
        IclinicReservationService _clinicReservationService;
        public MeetingController(ApplicationDbContext dbContext, IclinicReservationService clinicReservationService, IOptions<AgoraOptions> agoraOptions)
        {
            _dbContext = dbContext;
            _clinicReservationService = clinicReservationService;
            _agora = agoraOptions.Value;
        }
        private string GenerateToken(string _appId, string _appCertificate, string _channelName, uint _uid, uint _tokenExpirationInSeconds = 3600, uint _privilegeExpirationInSeconds = 3600)
        {
            string token = RtcTokenBuilder2.buildTokenWithUid(_appId, _appCertificate, _channelName, _uid, RtcTokenBuilder2.Role.RolePublisher, _tokenExpirationInSeconds, _privilegeExpirationInSeconds);
            return token;
        }

        static string GenerateUniqueChannelName()
        {
            string[] prefixes = { "Meta", "Neo", "X", "Sync", "Nex", "Ultra", "Hyper", "Smart", "Quick", "Core" };
            string[] suffixes = { "Link", "X", "Meet", "Sphere", "Room", "Sync", "Net", "Cast", "Flow", "Live" };
            string[] baseVariants = { "Agora", "Agor", "Agra", "Agoro", "Agorix", "Agorize" };

            Random random = new Random();
            string prefix = random.NextDouble() > 0.5 ? prefixes[random.Next(prefixes.Length)] : "";
            string baseVariant = baseVariants[random.Next(baseVariants.Length)];
            string suffix = random.NextDouble() > 0.5 ? suffixes[random.Next(suffixes.Length)] : "";

            return (prefix + baseVariant + suffix).Trim();
        }

        public async Task<IActionResult> Create(int Id)
        {
            if (!_agora.IsConfigured)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Video calls are not configured.");
            }

            string ChanneName = GenerateUniqueChannelName();
            //edit channel Name to ClinicReservation (provider of this reservation only; checked in the service)
            var outcome = await _clinicReservationService.CreateMeeting(Id, ChanneName, User.ToActor());
            var denied = this.Denial(outcome);
            if (denied != null)
            {
                return denied;
            }
            ClinicReservation clinicReservationdb = _clinicReservationService.GetById(Id);
            if (outcome.Succeeded && clinicReservationdb != null)
            {
                Random generator = new Random();
                // الاحتفاظ بالأرقام فقط
                string numericId = new string(clinicReservationdb.Clinic.ApplicationUserId.Where(char.IsDigit).ToArray());

                // استخراج أول 4 أرقام
                string ProviderCode = numericId.Substring(0, 4);


                uint Uid = uint.Parse(ProviderCode);
                string token = GenerateToken(_agora.AppId, _agora.AppCertificate, ChanneName, Uid);
                MeetingModel model = new MeetingModel()
                {
                    token = token,
                    channelName = ChanneName,
                    uId = Uid,
                    appId = _agora.AppId,
                    MeetinTime = clinicReservationdb.ConsultationTimeinMinutes

                };
                return View(model);
            }
            return NotFound();
           
        }
        [HttpGet]
        public async Task<IActionResult> Join(int Id ,string channel)
        {
            if (!_agora.IsConfigured)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Video calls are not configured.");
            }

            // Only the patient or the provider of this reservation may join its room.
            var (access, clinicReservationdb) = _clinicReservationService.GetForParticipant(Id, User.ToActor());
            var denied = this.Denial(access);
            if (denied != null)
            {
                return denied;
            }
            if (clinicReservationdb!.ChannelName != channel || channel==null)
            {
                return NotFound("Meeting Not Available ");
            }

            string userId = @User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            // الاحتفاظ بالأرقام فقط
            string numericId = new string(userId.Where(char.IsDigit).ToArray());

            // استخراج أول 4 أرقام
            string patientId = numericId.Substring(0, 4);

            string appId = _agora.AppId;
            string appcarfticate = _agora.AppCertificate;
            string channelName = channel;
            uint Uid = uint.Parse(patientId);
            string token = GenerateToken(appId, appcarfticate, channelName, Uid);

            MeetingModel model = new MeetingModel()
            {
                token = token,
                uId = Uid,
                channelName = channelName,
                appId = appId,
 

            };
            return View("Create", model);
        }
        


        [HttpPost]
        public IActionResult GetHostUser(string UId, string channel)
        {

            Meeting HostUser =_dbContext.Meetings.FirstOrDefault(h => h.channel == channel);

            int delay = 0;
            DateTime currentTime = DateTime.UtcNow; // وقت دخول المستخدم الجديد
            Meeting UserJoin = new Meeting();
            if (HostUser == null)
            {
                UserJoin = new Meeting()
                {
                    HosterUID = UId,
                    HosterJointime = currentTime,
                    channel=channel,
                    IsHosterLeave = false,
                   
                };
                _dbContext.Meetings.Add(UserJoin);

            }
            else
            {
                // حساب التأخير بالثواني بين وقت دخول المضيف ووقت دخول المستخدم الجديد
                delay = (int)(currentTime - HostUser.HosterJointime).TotalSeconds;

                HostUser.GuastUID = UId;
                HostUser.GuastJointime = currentTime;
                HostUser.channel = channel;
                HostUser.IsGuastLeave = false;
                HostUser.GuastdelayInSeconds = delay;

                _dbContext.Meetings.Update(HostUser);
                
            }
            _dbContext.SaveChanges();

            HostUser = _dbContext.Meetings.FirstOrDefault(h => h.channel == channel);
            return Json(new { HostUser, delay });
        }

        [HttpPost]
        public IActionResult EndUser(string UId, string channel)
        {

            Meeting HostUser = _dbContext.Meetings.FirstOrDefault(h => h.channel == channel);
            if (HostUser.HosterUID == UId)
            {
                HostUser.IsHosterLeave = true;
            }
            else
            {
                HostUser.IsGuastLeave = true;

            }
            _dbContext.Meetings.Update(HostUser);
            _dbContext.SaveChanges();

            return Json(new { HostUser });


        }
    }
}
