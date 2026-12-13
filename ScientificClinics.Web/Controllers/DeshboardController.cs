using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using NuGet.Common;
using ScientificClinics.Web.AgoraIO.TokenBuilders;
using ScientificClinics.Web.Models;
using System.Net.Http.Headers;
using System.Text;

namespace ScientificClinics.Web.Controllers
{
    public class DeshboardController : Controller
    {
         
        public string GenerateToken(string _appId,string _appCertificate, string _channelName, uint _uid, uint _tokenExpirationInSeconds = 3600 , uint _privilegeExpirationInSeconds = 3600)
        {
            string token =  RtcTokenBuilder2.buildTokenWithUid(_appId, _appCertificate, _channelName, _uid, RtcTokenBuilder2.Role.RolePublisher, _tokenExpirationInSeconds, _privilegeExpirationInSeconds);
            return token;
        }
        public IActionResult test()
        {
            string appId = "2b64039a27f94355975dc815bb2f298b";
            string appcarfticate = "243ed70e2dee4f8ab6cc55d59b2fb5b4";
            string channelName = "try";
            Random generator = new Random();
            string Code = generator.Next(0, 1000000).ToString("D6");
            uint Uid =  uint.Parse(Code);
            string token =  GenerateToken(appId,appcarfticate,channelName,Uid);
            
            MeetingModel model = new MeetingModel()
            {
                token = token,
                uId = Uid,
                channelName = channelName,
                appId = appId

            };
            return View("test",model);
        }

    }
}
