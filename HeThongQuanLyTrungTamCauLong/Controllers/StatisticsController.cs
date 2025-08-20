using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;
using NETZONE_Shared.DTOs.Statistics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace NETZONE_BackEnd.Controllers
{
    [Route("api/statistics")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class StatisticsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public StatisticsController(ApplicationDbContext context)
        {
            _context = context;
        }

        private (DateTime from, DateTime to) GetDateRange(string period)
        {
            var now = DateTime.UtcNow;
            DateTime from, to;

            switch (period.ToLower())
            {
                case "day": from = now.Date; to = from.AddDays(1); break;
                case "week":
                    int diff = (7 + (now.DayOfWeek - DayOfWeek.Monday)) % 7;
                    from = now.AddDays(-1 * diff).Date;
                    to = from.AddDays(7);
                    break;
                case "month": from = new DateTime(now.Year, now.Month, 1); to = from.AddMonths(1); break;
                case "year": from = new DateTime(now.Year, 1, 1); to = from.AddYears(1); break;
                default: from = now.Date; to = from.AddDays(1); break;
            }
            return (from, to);
        }

        // --- ENDPOINT MỚI: Gộp tất cả KPI vào một lệnh gọi cho hiệu quả ---
        [HttpGet("kpi-cards")]
        public async Task<ActionResult<KpiDto>> GetKpiCardData([FromQuery] string period)
        {
            var (from, to) = GetDateRange(period);
            var transactions = _context.TransactionHistories.Where(t => t.TransactionDate >= from && t.TransactionDate < to && !t.Type.Contains("Cancelled"));

            var courtRevenue = await transactions.Where(t => t.Type.Contains("CourtBooking")).SumAsync(t => t.Amount);
            var courseRevenue = await transactions.Where(t => t.Type.Contains("CourseRegistration")).SumAsync(t => t.Amount);

            var guestEmailSuffix = "@netzone.guest";
            var registeredUsersCount = await _context.Users.CountAsync(u => u.CreatedAt >= from && u.CreatedAt < to && !u.Email.EndsWith(guestEmailSuffix));

            return Ok(new KpiDto
            {
                CourseRevenue = courseRevenue,
                CourtRevenue = courtRevenue,
                TotalRevenue = courtRevenue + courseRevenue,
                RegisteredUsersCount = registeredUsersCount
            });
        }

        // --- ENDPOINT MỚI: TOP KHÁCH HÀNG ---
        [HttpGet("top-customers")]
        public async Task<ActionResult<IEnumerable<TopCustomerDto>>> GetTopCustomers([FromQuery] string period)
        {
            var (from, to) = GetDateRange(period);

            var topCustomers = await _context.TransactionHistories
                .Where(t => t.TransactionDate >= from && t.TransactionDate < to && t.UserId != null && !t.Type.Contains("Cancelled"))
                .Include(t => t.User)
                .GroupBy(t => new { t.User.FullName, t.User.Email })
                .Select(g => new TopCustomerDto
                {
                    FullName = g.Key.FullName ?? "Khách vãng lai",
                    Email = g.Key.Email,
                    TotalSpent = g.Sum(t => t.Amount)
                })
                .OrderByDescending(x => x.TotalSpent)
                .Take(10)
                .ToListAsync();

            return Ok(topCustomers);
        }

        // --- (Các endpoint cũ cho biểu đồ tròn vẫn có thể giữ lại nếu cần) ---
        [HttpGet("pie-chart-data")]
        public async Task<IActionResult> GetPieChartData([FromQuery] string period)
        {
            var (from, to) = GetDateRange(period);
            var transactions = _context.TransactionHistories.Where(t => t.TransactionDate >= from && t.TransactionDate < to && !t.Type.Contains("Cancelled"));
            var courtRevenue = await transactions.Where(t => t.Type.Contains("CourtBooking")).SumAsync(t => t.Amount);
            var courseRevenue = await transactions.Where(t => t.Type.Contains("CourseRegistration")).SumAsync(t => t.Amount);
            return Ok(new[] {
                new { label = "Doanh thu đặt sân", value = courtRevenue },
                new { label = "Doanh thu khóa học", value = courseRevenue }
            });
        }
    }
}