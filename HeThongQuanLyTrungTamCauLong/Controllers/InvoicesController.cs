using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs.Invoices;
using NETZONE_Shared.Models;
using System.Security.Claims;

namespace NETZONE_BackEnd.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin,Employee")]
    public class InvoicesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public InvoicesController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<InvoiceDto>>> GetInvoices([FromQuery] InvoiceQueryParameters query)
        {
            // Lấy vai trò của người dùng hiện tại
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isUserAdmin = User.IsInRole("Admin");

            var dbQuery = _context.TransactionHistories
                .Include(t => t.User)
                .Where(t => t.Amount > 0 &&
                            t.Type != "CourtBookingPending" &&
                            t.Type != "CourtLocking");

            // Phân quyền cho Employee và Admin
            if (User.IsInRole("Employee") && !isUserAdmin)
            {
                // Employee chỉ được xem hóa đơn đặt sân
                dbQuery = dbQuery.Where(t => t.CourtBookingId.HasValue);
            }
            // Admin có thể xem tất cả các loại hóa đơn

            // Lọc theo loại hóa đơn (chỉ áp dụng cho Admin)
            if (isUserAdmin && !string.IsNullOrEmpty(query.Type))
            {
                if (query.Type.Equals("CourtBooking", StringComparison.OrdinalIgnoreCase))
                {
                    dbQuery = dbQuery.Where(t => t.CourtBookingId.HasValue);
                }
                else if (query.Type.Equals("CourseRegistration", StringComparison.OrdinalIgnoreCase))
                {
                    dbQuery = dbQuery.Where(t => t.CourseRegistrationId.HasValue);
                }
            }

            // Lọc theo khoảng thời gian
            if (query.StartDate.HasValue)
            {
                dbQuery = dbQuery.Where(t => t.TransactionDate >= query.StartDate.Value);
            }
            if (query.EndDate.HasValue)
            {
                // Thêm 1 ngày để bao gồm cả ngày kết thúc
                dbQuery = dbQuery.Where(t => t.TransactionDate < query.EndDate.Value.AddDays(1));
            }
            else if (!string.IsNullOrEmpty(query.Period))
            {
                DateTime now = DateTime.UtcNow;
                switch (query.Period.ToLower())
                {
                    case "day":
                        dbQuery = dbQuery.Where(t => t.TransactionDate.Date == now.Date);
                        break;
                    case "week":
                        var startOfWeek = now.AddDays(DayOfWeek.Sunday - now.DayOfWeek);
                        dbQuery = dbQuery.Where(t => t.TransactionDate >= startOfWeek && t.TransactionDate <= now);
                        break;
                    case "month":
                        dbQuery = dbQuery.Where(t => t.TransactionDate.Month == now.Month && t.TransactionDate.Year == now.Year);
                        break;
                    case "year":
                        dbQuery = dbQuery.Where(t => t.TransactionDate.Year == now.Year);
                        break;
                }
            }

            var invoices = await dbQuery
                .OrderByDescending(t => t.TransactionDate)
                .Select(t => new InvoiceDto
                {
                    Id = t.Id,
                    UserId = t.UserId,
                    FullName = t.User.FullName,
                    TransactionDate = t.TransactionDate,
                    Amount = t.Amount,
                    Type = t.CourtBookingId.HasValue ? "CourtBooking" : (t.CourseRegistrationId.HasValue ? "CourseRegistration" : t.Type),
                    Description = t.Description,
                    PaymentMethod = t.PaymentMethod,
                    Status = "Success", // Vì chỉ lấy các giao dịch thành công
                    RelatedBookingId = t.CourtBookingId,
                    RelatedRegistrationId = t.CourseRegistrationId
                })
                .ToListAsync();

            return Ok(invoices);
        }
    }
}