using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;
using NETZONE_Shared.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace NETZONE_BackEnd.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Yêu cầu tất cả các API trong đây phải đăng nhập
    public class NotificationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public NotificationsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // API MỚI: Lấy tất cả thông báo của người dùng hiện tại
        [HttpGet("my-notifications")]
        public async Task<ActionResult<IEnumerable<UserNotificationDto>>> GetMyNotifications()
        {
            // Lấy ID người dùng từ token
            var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var notifications = await _context.UserNotifications
                .Include(un => un.Notification)
                    .ThenInclude(n => n.SentBy) // Nối bảng để lấy tên Admin đã gửi
                .Where(un => un.UserId == userId)
                .OrderByDescending(un => un.Notification.CreatedAt)
                .Select(un => new UserNotificationDto
                {
                    Id = un.Id,
                    NotificationId = un.NotificationId,
                    Title = un.Notification.Title,
                    Message = un.Notification.Message,
                    CreatedAt = un.Notification.CreatedAt,
                    SentByAdminName = un.Notification.SentBy.FullName ?? "Admin", // Lấy tên Admin
                    IsRead = un.IsRead
                })
                .ToListAsync();

            return Ok(notifications);
        }

        // <<< THÊM MỚI: API LẤY SỐ LƯỢNG THÔNG BÁO CHƯA ĐỌC >>>
        [HttpGet("unread-count")]
        public async Task<ActionResult<int>> GetUnreadCount()
        {
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(userIdString, out var userId))
            {
                return Unauthorized();
            }

            var count = await _context.UserNotifications
                .CountAsync(n => n.UserId == userId && !n.IsRead);

            return Ok(count);
        }

        // API MỚI: Đánh dấu một thông báo là đã đọc
        [HttpPost("mark-as-read/{userNotificationId}")]
        public async Task<IActionResult> MarkAsRead(int userNotificationId)
        {
            var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            // Tìm đúng bản ghi UserNotification của người dùng này
            var userNotification = await _context.UserNotifications
                .FirstOrDefaultAsync(un => un.Id == userNotificationId && un.UserId == userId);

            if (userNotification == null)
            {
                // Không tìm thấy hoặc không có quyền truy cập
                return NotFound("Không tìm thấy thông báo.");
            }

            // Chỉ cập nhật nếu nó chưa được đọc
            if (!userNotification.IsRead)
            {
                userNotification.IsRead = true;
                userNotification.ReadAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            return NoContent(); // Trả về 204 No Content khi thành công
        }


        // API gửi thông báo của Admin (giữ nguyên)
        [HttpPost("send")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> SendNotification([FromBody] NotificationCreateDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var adminId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var notification = new Notification
            {
                Title = dto.Title,
                Message = dto.Message,
                CreatedAt = DateTime.UtcNow,
                SentById = adminId
            };
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            List<ApplicationUser> targetUsers;
            if (string.IsNullOrEmpty(dto.TargetRole) || dto.TargetRole.Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                targetUsers = await _userManager.Users.ToListAsync();
            }
            else
            {
                targetUsers = (await _userManager.GetUsersInRoleAsync(dto.TargetRole)).ToList();
            }

            if (!targetUsers.Any())
            {
                return NotFound($"Không tìm thấy người dùng nào với vai trò '{dto.TargetRole}'.");
            }

            var userNotifications = targetUsers.Select(user => new UserNotification
            {
                NotificationId = notification.Id,
                UserId = user.Id,
                IsRead = false
            }).ToList();

            _context.UserNotifications.AddRange(userNotifications);
            await _context.SaveChangesAsync();

            return Ok(new { message = $"Thông báo đã được gửi thành công đến {targetUsers.Count} người dùng." });
        }
    }
}
