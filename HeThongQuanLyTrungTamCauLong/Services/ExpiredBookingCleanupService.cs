using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.Models;
namespace NETZONE_BackEnd.Services
{
    public class ExpiredBookingCleanupService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<ExpiredBookingCleanupService> _logger;

        public ExpiredBookingCleanupService(IServiceProvider serviceProvider, ILogger<ExpiredBookingCleanupService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Expired Booking Cleanup Service is starting.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                        // Tìm các booking Pending đã quá 15 phút
                        var expirationTime = DateTime.UtcNow.AddMinutes(-15);
                        var expiredBookings = await dbContext.CourtBookings
                            .Where(b => b.Status == BookingStatus.Pending && b.BookingTime <= expirationTime)
                            .ToListAsync(stoppingToken);

                        if (expiredBookings.Any())
                        {
                            foreach (var booking in expiredBookings)
                            {
                                booking.Status = BookingStatus.Expired;
                                _logger.LogInformation($"Booking ID {booking.Id} has expired and status updated.");
                            }
                            await dbContext.SaveChangesAsync(stoppingToken);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "An error occurred while cleaning up expired bookings.");
                }

                // Chờ 5 phút trước khi chạy lại
                await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
            }

            _logger.LogInformation("Expired Booking Cleanup Service is stopping.");
        }
    }
}
