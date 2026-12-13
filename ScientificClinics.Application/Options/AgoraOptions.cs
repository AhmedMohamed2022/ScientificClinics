namespace ScientificClinics.Application.Options
{
    /// <summary>
    /// Agora credentials. Bound from configuration section "Agora" (user-secrets / environment variables).
    /// The App Certificate is server-side only: it must never be written into a view, a script or an API response.
    /// </summary>
    public sealed class AgoraOptions
    {
        public const string SectionName = "Agora";

        public string AppId { get; set; } = string.Empty;

        public string AppCertificate { get; set; } = string.Empty;

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(AppId) && !string.IsNullOrWhiteSpace(AppCertificate);
    }
}
