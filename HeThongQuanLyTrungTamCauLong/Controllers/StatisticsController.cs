using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using System;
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

        // Tổng doanh thu theo loại (sân hoặc khóa học) và khoảng thời gian
        [HttpGet("revenue")]
        public async Task<IActionResult> GetRevenue(
            [FromQuery] string type, // "court" hoặc "course"
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to)
        {
            if (from == null) from = DateTime.UtcNow.Date;
            if (to == null) to = DateTime.UtcNow.Date.AddDays(1);

            IQueryable<NETZONE_Shared.Models.TransactionHistory> query = _context.TransactionHistories
                .Where(t => t.TransactionDate >= from && t.TransactionDate < to);

            if (type == "court")
                query = query.Where(t => t.Type == "CourtBookingOnline");
            else if (type == "course")
                query = query.Where(t => t.Type == "CourseRegistrationOnline");

            var total = await query.SumAsync(t => t.Amount);

            return Ok(new { type, from, to, total });
        }

        // Thống kê doanh thu theo ngày, tuần, tháng, năm
        [HttpGet("revenue-by-period")]
        public async Task<IActionResult> GetRevenueByPeriod([FromQuery] string period, [FromQuery] string type)
        {
            var now = DateTime.UtcNow;
            DateTime from, to;

            switch (period)
            {
                case "day":
                    from = now.Date;
                    to = from.AddDays(1);
                    break;
                case "week":
                    int diff = (7 + (now.DayOfWeek - DayOfWeek.Monday)) % 7;
                    from = now.AddDays(-1 * diff).Date;
                    to = from.AddDays(7);
                    break;
                case "month":
                    from = new DateTime(now.Year, now.Month, 1);
                    to = from.AddMonths(1);
                    break;
                case "year":
                    from = new DateTime(now.Year, 1, 1);
                    to = from.AddYears(1);
                    break;
                default:
                    return BadRequest("period phải là day, week, month hoặc year");
            }

            IQueryable<NETZONE_Shared.Models.TransactionHistory> query = _context.TransactionHistories
                .Where(t => t.TransactionDate >= from && t.TransactionDate < to);

            if (type == "court")
                query = query.Where(t => t.Type == "CourtBookingOnline");
            else if (type == "course")
                query = query.Where(t => t.Type == "CourseRegistrationOnline");

            var total = await query.SumAsync(t => t.Amount);

            return Ok(new { period, type, from, to, total });
        }

        // Thống kê doanh thu cho biểu đồ theo ngày, tuần, tháng, năm
        [HttpGet("revenue-chart")]
        public async Task<IActionResult> GetRevenueChart([FromQuery] string period)
        {
            var now = DateTime.UtcNow;
            var result = new List<object>();

            if (period == "day")
            {
                var from = now.Date;
                for (int h = 0; h < 24; h++)
                {
                    var start = from.AddHours(h);
                    var end = start.AddHours(1);
                    var value = await _context.TransactionHistories
                        .Where(t => t.TransactionDate >= start && t.TransactionDate < end)
                        .SumAsync(t => (decimal?)t.Amount) ?? 0;
                    result.Add(new { Label = $"{h}h", Value = (double)value });
                }
            }
            else if (period == "week")
            {
                int diff = (7 + (now.DayOfWeek - DayOfWeek.Monday)) % 7;
                var monday = now.AddDays(-1 * diff).Date;
                string[] days = { "T2", "T3", "T4", "T5", "T6", "T7", "CN" };
                for (int i = 0; i < 7; i++)
                {
                    var start = monday.AddDays(i);
                    var end = start.AddDays(1);
                    var value = await _context.TransactionHistories
                        .Where(t => t.TransactionDate >= start && t.TransactionDate < end)
                        .SumAsync(t => (decimal?)t.Amount) ?? 0;
                    result.Add(new { Label = days[i], Value = (double)value });
                }
            }
            else if (period == "month")
            {
                var firstDay = new DateTime(now.Year, now.Month, 1);
                for (int w = 0; w < 4; w++)
                {
                    var start = firstDay.AddDays(w * 7);
                    var end = start.AddDays(7);
                    var value = await _context.TransactionHistories
                        .Where(t => t.TransactionDate >= start && t.TransactionDate < end)
                        .SumAsync(t => (decimal?)t.Amount) ?? 0;
                    result.Add(new { Label = $"Tuần {w + 1}", Value = (double)value });
                }
            }
            else if (period == "year")
            {
                for (int m = 1; m <= 12; m++)
                {
                    var start = new DateTime(now.Year, m, 1);
                    var end = start.AddMonths(1);
                    var value = await _context.TransactionHistories
                        .Where(t => t.TransactionDate >= start && t.TransactionDate < end)
                        .SumAsync(t => (decimal?)t.Amount) ?? 0;
                    result.Add(new { Label = $"Tháng {m}", Value = (double)value });
                }
            }
            else
            {
                return BadRequest("period phải là day, week, month hoặc year");
            }

            return Ok(result);
        }
    }
}