using Microsoft.Extensions.Options;
using ScientificClinics.Application.Options;

namespace ScientificClinics.Application.Reservations
{
    /// <summary>Appointment dates and times are wall-clock values in App:TimeZoneId. Compare them with this clock only.</summary>
    public class ClinicClock
    {
        private readonly TimeProvider _time;
        private readonly TimeZoneInfo _zone;

        public ClinicClock(IOptions<AppOptions> options, TimeProvider time)
        {
            _time = time;
            _zone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZoneId);
        }

        public DateTime Now => TimeZoneInfo.ConvertTime(_time.GetUtcNow(), _zone).DateTime;

        public static DateTime StartOf(DateOnly date, TimeOnly start) => date.ToDateTime(start);

        public static DateTime EndOf(DateOnly date, TimeOnly start, TimeOnly end) =>
            end > start ? date.ToDateTime(end) : date.AddDays(1).ToDateTime(end);
    }
}
