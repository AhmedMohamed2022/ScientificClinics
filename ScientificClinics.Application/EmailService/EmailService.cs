using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace ScientificClinics.Application.EmailService
{
    public class EmailService : IEmailService
    {
        private const string Success = "Success";
        private const string Failed = "Failed";
        private const string SenderDisplayName = "العيادات العلمية";

        private readonly EmailSettings _settings;
        private readonly IWebHostEnvironment _hostEnvironment;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IOptions<EmailSettings> options, IWebHostEnvironment hostEnvironment, ILogger<EmailService> logger)
        {
            _settings = options.Value;
            _hostEnvironment = hostEnvironment;
            _logger = logger;
        }

        public async Task<string> NewReservation(string Email, string username, string clinicnName, string date, string startTime, string endTime, int minutes, string Link)
        {
            const string subject = "اشعار بحجز جديد";
            return await SendAsync(Email, subject, "NewReservation.html", subject,
                ("{username}", username),
                ("{clinicName}", clinicnName),
                ("{date}", date),
                ("{startTime}", startTime),
                ("{endTime}", endTime),
                ("{Minutes}", minutes.ToString()),
                ("{link}", Link));
        }

        public async Task<string> SendEmail(string Email, string Link)
        {
            // NOTE: template "test.html" does not exist in wwwroot, so this overload always fails (logged).
            // It has no callers; kept only so the IEmailService contract is unchanged in Phase 0.
            const string subject = "العيادات العلمية";
            return await SendAsync(Email, subject, "test.html", "Welcome",
                ("{Link}", Link));
        }

        public async Task<string> SendEmailTo(string ProviderEmail, string page, string username, DateOnly date, string start, string end, string Link = null, string Link2 = null)
        {
            const string subject = "تذكير بموعد استشارة قادم";
            if (page == "ResearcherMsg.html")
            {
                return await SendAsync(ProviderEmail, subject, page, subject,
                    ("{username}", username),
                    ("{Date}", date.ToString()),
                    ("{start}", start),
                    ("{end}", end),
                    ("{Link}", Link),
                    ("{Link2}", Link2));
            }

            return await SendAsync(ProviderEmail, subject, page, subject,
                ("{username}", username),
                ("{Date}", date.ToString()),
                ("{start}", start),
                ("{end}", end));
        }

        public async Task<string> SendEmail(string ProviderEmail, string page, string username, string Msg, string subject)
        {
            return await SendAsync(ProviderEmail, subject, page, subject,
                ("{username}", username),
                ("{msg}", Msg));
        }

        public async Task<string> SendComplaint(string ProviderEmail, string AdminName, string UserName, string UserEmail, string Msg, string Link)
        {
            const string subject = "إشعار بشكوى جديدة";
            return await SendAsync(ProviderEmail, subject, "Complaint.html", subject,
                ("{adminName}", AdminName),
                ("{username}", UserName),
                ("{Email}", UserEmail),
                ("{Date}", DateTime.Now.ToString("dd-MM-yyyy hh:mm tt")),
                ("{Complaint}", Msg),
                ("{link}", Link));
        }

        public async Task<string> FinishService(string ProviderEmail, string page, string subject, string UserName, decimal value, decimal CurrentBalance, string clinicName)
        {
            return await SendAsync(ProviderEmail, subject, page, subject,
                ("{username}", UserName),
                ("{value}", value.ToString()),
                ("{clinicName}", clinicName),
                ("{date}", DateTime.Now.ToString("dd-MM-yyyy hh:mm tt")),
                ("{CurrentBalance}", CurrentBalance.ToString()));
        }

        /// <summary>
        /// Single send path for every email. Reads the HTML template from wwwroot, applies the placeholder
        /// replacements in the given order (same semantics as the previous per-method code), sends via SMTP and
        /// returns "Success" / "Failed". Never throws; failures are logged.
        /// </summary>
        private async Task<string> SendAsync(string toEmail, string subject, string templateFile, string textBody,
            params (string Key, string? Value)[] replacements)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_settings.Host) || string.IsNullOrWhiteSpace(_settings.FromEmail))
                {
                    _logger.LogWarning(
                        "Email '{Subject}' was not sent: emailSettings:host and emailSettings:FromEmail must be configured.",
                        subject);
                    return Failed;
                }

                var filePath = Path.Combine(_hostEnvironment.WebRootPath, templateFile);
                var htmlBody = await System.IO.File.ReadAllTextAsync(filePath);
                foreach (var (key, value) in replacements)
                {
                    // Every value is user or admin text: encode it so it can never become markup.
                    htmlBody = htmlBody.Replace(key, System.Net.WebUtility.HtmlEncode(value ?? ""));
                }

                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(SenderDisplayName, _settings.FromEmail));
                message.To.Add(new MailboxAddress(SenderDisplayName, toEmail));
                message.Subject = subject;
                message.Body = new BodyBuilder { HtmlBody = htmlBody, TextBody = textBody }.ToMessageBody();

                using var client = new SmtpClient();
                await client.ConnectAsync(_settings.Host, _settings.Port, SecureSocketOptions.Auto);

                // No password configured => skip authentication (local fake SMTP server in development).
                if (!string.IsNullOrEmpty(_settings.Password))
                {
                    var login = string.IsNullOrWhiteSpace(_settings.UserName) ? _settings.FromEmail : _settings.UserName;
                    await client.AuthenticateAsync(login, _settings.Password);
                }

                await client.SendAsync(message);
                await client.DisconnectAsync(true);
                return Success;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email '{Subject}' (template {Template}).", subject, templateFile);
                return Failed;
            }
        }
    }
}
