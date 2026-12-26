using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ScientificClinics.Application.Reservations;

namespace ScientificClinics.Application.ReminderService
{
    /// <summary>Runs the time-driven booking work every 5 minutes. A failed round is logged and retried.</summary>
    public class ReminderService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ReminderService> _logger;

        public ReminderService(IServiceScopeFactory scopeFactory, ILogger<ReminderService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Yield();   // do not hold up application start
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
            do
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var jobs = scope.ServiceProvider.GetRequiredService<IReservationJobs>();
                    await jobs.ExpireUnansweredAsync();
                    await jobs.SettleAgoraAsync();
                    await jobs.SendRemindersAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "The reservation background round failed.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
