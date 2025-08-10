using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity; // Để inject UserManager
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs.Feedback; // Sử dụng DTO của FeedbackRequestDto
using NETZONE_Shared.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

[Route("api/[controller]")]
[ApiController]
// [Authorize] // Bỏ comment nếu bạn muốn chỉ người dùng đã đăng nhập mới có thể gửi feedback
public class FeedbacksController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public FeedbacksController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // POST: api/Feedbacks - Gửi một phản hồi mới
    [HttpPost]
    public async Task<ActionResult<Feedback>> PostFeedback([FromBody] FeedbackRequestDto request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        // Kiểm tra xem UserId có tồn tại không
        var userExists = await _userManager.FindByIdAsync(request.UserId.ToString());
        if (userExists == null)
        {
            return NotFound("Người dùng không tồn tại.");
        }

        var feedback = new Feedback
        {
            UserId = request.UserId,
            Subject = request.Subject,
            Message = request.Message,
            CreatedAt = DateTime.UtcNow // Ghi lại thời gian tạo phản hồi
        };

        _context.Feedbacks.Add(feedback);
        await _context.SaveChangesAsync();

        // Trả về 201 Created với location của resource mới
        return CreatedAtAction(nameof(GetFeedback), new { id = feedback.Id }, feedback);
    }

    // GET: api/Feedbacks/5 - Lấy một phản hồi theo ID (Hữu ích cho việc kiểm tra hoặc hiển thị chi tiết)
    [HttpGet("{id}")]
    public async Task<ActionResult<Feedback>> GetFeedback(int id)
    {
        var feedback = await _context.Feedbacks
                                     .Include(f => f.User) // Bao gồm thông tin người gửi
                                     .FirstOrDefaultAsync(f => f.Id == id);

        if (feedback == null)
        {
            return NotFound();
        }

        return feedback;
    }

    // GET: api/Feedbacks/user/{userId} - Lấy tất cả phản hồi của một người dùng
    [HttpGet("user/{userId}")]
    public async Task<ActionResult<IEnumerable<Feedback>>> GetUserFeedbacks(Guid userId)
    {
        var userFeedbacks = await _context.Feedbacks
                                          .Where(f => f.UserId == userId)
                                          .OrderByDescending(f => f.CreatedAt)
                                          .ToListAsync();

        if (!userFeedbacks.Any())
        {
            return NotFound("Không tìm thấy phản hồi nào cho người dùng này.");
        }

        return Ok(userFeedbacks);
    }

    // DELETE: api/Feedbacks/5 - Xóa một phản hồi (thường yêu cầu quyền Admin)
    // [Authorize(Roles = "Admin")] // Bỏ comment nếu chỉ Admin được xóa
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteFeedback(int id)
    {
        var feedback = await _context.Feedbacks.FindAsync(id);
        if (feedback == null)
        {
            return NotFound();
        }

        _context.Feedbacks.Remove(feedback);
        await _context.SaveChangesAsync();

        return NoContent(); // Trả về 204 No Content cho thành công xóa
    }

    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<IEnumerable<FeedbackAdminViewDto>>> GetFeedbacksForAdmin([FromQuery] string? role)
    {
        var query = _context.Feedbacks
            .Include(f => f.User) // Nối bảng với User để lấy FullName
            .AsQueryable();

        // Lấy thông tin vai trò của người dùng
        var feedbackViews = await (from feedback in query
                                   join userRole in _context.UserRoles on feedback.UserId equals userRole.UserId
                                   join roleEntity in _context.Roles on userRole.RoleId equals roleEntity.Id
                                   select new FeedbackAdminViewDto
                                   {
                                       Id = feedback.Id,
                                       Subject = feedback.Subject,
                                       Message = feedback.Message,
                                       CreatedAt = feedback.CreatedAt,
                                       UserId = feedback.UserId,
                                       SenderFullName = feedback.User.FullName,
                                       SenderRole = roleEntity.Name // Lấy tên vai trò
                                   })
                                   .OrderByDescending(f => f.CreatedAt)
                                   .ToListAsync();

        // Lọc theo vai trò nếu có tham số `role` được truyền vào
        if (!string.IsNullOrEmpty(role))
        {
            feedbackViews = feedbackViews.Where(f => f.SenderRole.Equals(role, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return Ok(feedbackViews);
    }
}