namespace ScientificClinics.Application.Dtos
{
    /// <summary>External meeting links: HTTPS on an exact Zoom or Google Meet host, nothing else.</summary>
    public static class MeetingLinkPolicy
    {
        public static bool TryNormalize(string? value, out string url)
        {
            url = "";
            if (string.IsNullOrWhiteSpace(value)) return false;
            string text = value.Trim();
            if (!text.Contains("://")) text = "https://" + text;
            if (!Uri.TryCreate(text, UriKind.Absolute, out Uri? uri)) return false;
            if (uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo.Length != 0 || !uri.IsDefaultPort) return false;

            string host = uri.IdnHost.ToLowerInvariant();
            bool allowed = host == "zoom.us" || host.EndsWith(".zoom.us") || host == "meet.google.com";
            if (!allowed) return false;
            url = uri.AbsoluteUri;
            return true;
        }

        /// <summary>The link if it may be shown as a link, otherwise null.</summary>
        public static string? Safe(string? value) => TryNormalize(value, out string url) ? url : null;
    }
}
