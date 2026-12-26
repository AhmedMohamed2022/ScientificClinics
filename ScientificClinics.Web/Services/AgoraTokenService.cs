using Microsoft.Extensions.Options;
using ScientificClinics.Application.AgoraTokens;
using ScientificClinics.Application.Options;
using ScientificClinics.Web.AgoraIO.TokenBuilders;

namespace ScientificClinics.Web.Services
{
    /// <summary>The only place that reads the App Certificate.</summary>
    public class AgoraTokenService : IAgoraTokenService
    {
        private readonly AgoraOptions _options;

        public AgoraTokenService(IOptions<AgoraOptions> options) => _options = options.Value;

        public bool IsConfigured => _options.IsConfigured;
        public string AppId => _options.AppId;

        public string BuildToken(string channel, uint uid, uint seconds) =>
            RtcTokenBuilder2.buildTokenWithUid(_options.AppId, _options.AppCertificate, channel, uid,
                RtcTokenBuilder2.Role.RolePublisher, seconds, seconds);
    }
}
