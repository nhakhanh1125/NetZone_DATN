using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;
using NETZONE_Shared.Models;
using System.Security.Claims;
using System.Threading.Tasks;

[Route("api/lessoncomments")]
[ApiController]
[Authorize(Roles = "Coach")]
public class LessonCommentsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public LessonCommentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // API để lấy nhận xét cũ (nếu có)
    [HttpGet("{scheduleId}")]
    public async Task<IActionResult> GetCommentForSchedule(int scheduleId)
    {
        // Sửa lại cho an toàn hơn
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var coachId))
        {
            // Nếu token không hợp lệ, trả về lỗi 401 thay vì gây sập server
            return Unauthorized("Token của người dùng không hợp lệ.");
        }

        var comment = await _context.LessonComments
            .FirstOrDefaultAsync(c => c.ClassScheduleId == scheduleId && c.AuthorId == coachId);

        if (comment == null)
        {
            return Ok(new { content = "" });
        }

        return Ok(new { content = comment.Content });
    }

    // API để lưu nhận xét mới hoặc cập nhật nhận xét cũ
    [HttpPost]
    public async Task<IActionResult> SaveComment([FromBody] LessonCommentCreateDto dto)
    {
        var coachId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // Kiểm tra xem đã có comment cho buổi học này chưa (logic upsert)
        var existingComment = await _context.LessonComments
            .FirstOrDefaultAsync(c => c.ClassScheduleId == dto.ClassScheduleId && c.AuthorId == coachId);

        if (existingComment != null)
        {
            // Nếu có rồi thì cập nhật
            existingComment.Content = dto.Content;
            existingComment.CreatedAt = DateTime.UtcNow;
        }
        else
        {
            // Nếu chưa có thì tạo mới
            var newComment = new LessonComment
            {
                ClassScheduleId = dto.ClassScheduleId,
                Content = dto.Content,
                AuthorId = coachId,
                CreatedAt = DateTime.UtcNow
            };
            _context.LessonComments.Add(newComment);
        }

        await _context.SaveChangesAsync();
        return Ok(new { message = "Lưu nhận xét thành công." });
    }
}