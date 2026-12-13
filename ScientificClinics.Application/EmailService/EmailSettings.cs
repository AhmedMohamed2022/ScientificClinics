namespace ScientificClinics.Application.EmailService
{
    /// <summary>
    /// SMTP settings. Bound from configuration section "emailSettings" (user-secrets / environment variables).
    /// Keys: emailSettings:host, :port, :UserName, :password, :FromEmail (binding is case-insensitive).
    /// </summary>
    public class EmailSettings
    {
        public const string SectionName = "emailSettings";

        public string Host { get; set; } = string.Empty;

        public int Port { get; set; } = 587;

        /// <summary>SMTP login. Falls back to <see cref="FromEmail"/> when empty (e.g. Brevo needs a separate login).</summary>
        public string UserName { get; set; } = string.Empty;

        /// <summary>When empty, SMTP authentication is skipped (local fake SMTP server).</summary>
        public string Password { get; set; } = string.Empty;

        public string FromEmail { get; set; } = string.Empty;
    }
}
