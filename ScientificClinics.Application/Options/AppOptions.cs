namespace ScientificClinics.Application.Options
{
    public class AppOptions
    {
        public const string SectionName = "App";

        /// <summary>Public address of the site, used for links in e-mails.</summary>
        public string BaseUrl { get; set; } = "https://sclinic.arid.my";

        public string TimeZoneId { get; set; } = "Asia/Baghdad";

        public string Url(string path) => BaseUrl.TrimEnd('/') + path;
    }
}
