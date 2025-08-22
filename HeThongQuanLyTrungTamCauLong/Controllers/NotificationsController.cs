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
    [Authorize] 
    public class NotificationsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public NotificationsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }
        [HttpGet("unread-count")]
        [Authorize]
        public async Task<IActionResult> GetUnreadNotificationCount()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return Unauthorized();
            }

            var unreadCount = await _context.UserNotifications
       .CountAsync(un => un.UserId == userId && !un.IsRead);

            return Ok(unreadCount);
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


        // Trong file Controllers/NotificationsController.cs

        [HttpPost("send")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> SendNotification([FromBody] NotificationCreateDto dto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Lấy ID của Admin đang thực hiện hành động
            var adminIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(adminIdString, out var adminId))
            {
                return Unauthorized("Token không hợp lệ.");
            }

            // 1. Tạo bản ghi Notification chính
            var notification = new Notification
            {
                Title = dto.Title,
                Message = dto.Message,
                CreatedAt = DateTime.UtcNow,
                SentById = adminId
            };
            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync(); // Lưu để lấy Notification.Id

            // 2. Xác định danh sách người dùng mục tiêu
            List<ApplicationUser> targetUsers = new();
            string successMessage;

            // Ưu tiên gửi cho người dùng cụ thể nếu có email được cung cấp
            if (!string.IsNullOrWhiteSpace(dto.TargetUserEmail))
            {
                var targetUser = await _userManager.FindByEmailAsync(dto.TargetUserEmail);
                if (targetUser == null)
                {
                    return NotFound($"Không tìm thấy người dùng với email '{dto.TargetUserEmail}'.");
                }
                targetUsers.Add(targetUser);
                successMessage = $"Thông báo đã được gửi thành công đến người dùng: {targetUser.FullName ?? targetUser.UserName}.";
            }
            // Nếu không, gửi theo vai trò
            else
            {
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
                successMessage = $"Thông báo đã được gửi thành công đến {targetUsers.Count} người dùng.";
            }

            // 3. Tạo các bản ghi UserNotification để liên kết thông báo với người dùng
            var userNotifications = targetUsers.Select(user => new UserNotification
            {
                NotificationId = notification.Id,
                UserId = user.Id,
                IsRead = false
            }).ToList();

            _context.UserNotifications.AddRange(userNotifications);
            await _context.SaveChangesAsync();

            // 4. Trả về thông báo thành công
            return Ok(new { message = successMessage });
        }
    }
}
