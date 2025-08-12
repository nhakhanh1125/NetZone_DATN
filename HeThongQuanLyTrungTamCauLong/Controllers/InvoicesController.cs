using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs.Invoices;
using NETZONE_Shared.Models;
using System.Security.Claims;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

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
            var isUserAdmin = User.IsInRole("Admin");
            var dbQuery = _context.TransactionHistories.Include(t => t.User).AsQueryable();

            // Phân quyền cho Employee và Admin
            if (User.IsInRole("Employee") && !isUserAdmin)
            {
                dbQuery = dbQuery.Where(t => t.CourtBookingId.HasValue);
            }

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

            // Mặc định là hiển thị các hóa đơn "Đã thanh toán"
            var finalStatus = string.IsNullOrEmpty(query.Status) ? "Paid" : query.Status;

            // Lọc theo trạng thái
            switch (finalStatus.ToLower())
            {
                case "paid":
                    dbQuery = dbQuery.Where(t => t.Amount > 0);
                    break;
                case "unpaid":
                    dbQuery = dbQuery.Where(t => t.PaymentMethod == "Pending" && t.Amount > 0);
                    break;
                case "pending":
                    dbQuery = dbQuery.Where(t => t.Type == "CourtBookingPending");
                    break;
                case "cancelled":
                    dbQuery = dbQuery.Where(t => t.Description.Contains("Cancelled")); // Giả định có trường này để lọc
                    break;
            }

            // Lọc theo khoảng thời gian
            if (query.StartDate.HasValue)
            {
                dbQuery = dbQuery.Where(t => t.TransactionDate.Date >= query.StartDate.Value.Date);
            }
            if (query.EndDate.HasValue)
            {
                dbQuery = dbQuery.Where(t => t.TransactionDate.Date <= query.EndDate.Value.Date);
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
                        DayOfWeek currentDayOfWeek = now.DayOfWeek;
                        int daysUntilMonday = (int)currentDayOfWeek - (int)DayOfWeek.Monday;
                        if (daysUntilMonday < 0) daysUntilMonday += 7;
                        DateTime startOfWeek = now.AddDays(-daysUntilMonday).Date;
                        dbQuery = dbQuery.Where(t => t.TransactionDate.Date >= startOfWeek && t.TransactionDate.Date <= now.Date);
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
                    Status = finalStatus,
                    RelatedBookingId = t.CourtBookingId,
                    RelatedRegistrationId = t.CourseRegistrationId
                })
                .ToListAsync();

            return Ok(invoices);
        }
    }
}