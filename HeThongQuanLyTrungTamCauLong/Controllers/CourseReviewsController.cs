using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;
using NETZONE_Shared.Models;
using System.Security.Claims;

[Route("api/[controller]")]
[ApiController]
public class CourseReviewsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public CourseReviewsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // POST: api/coursereviews - Học viên gửi đánh giá mới
    [HttpPost]
    [Authorize] // Yêu cầu đăng nhập
    public async Task<IActionResult> PostReview([FromBody] CourseReviewCreateDto createDto)
    {
        var studentIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(studentIdString, out var studentId))
        {
            return Unauthorized();
        }

        // Kiểm tra xem học viên có thực sự đã đăng ký khóa học này không
        var isRegistered = await _context.CourseRegistrations
            .AnyAsync(cr => cr.StudentId == studentId && cr.CourseClass.CourseId == createDto.CourseId);

        if (!isRegistered)
        {
            return Forbid("Bạn chỉ có thể đánh giá khóa học mà bạn đã tham gia.");
        }

        var review = new CourseReview
        {
            StudentId = studentId,
            CourseId = createDto.CourseId,
            Rating = createDto.Rating,
            Comment = createDto.Comment,
            CreatedAt = DateTime.UtcNow,
            // Không có Status vì bạn đã yêu cầu bỏ chức năng duyệt
        };

        _context.CourseReviews.Add(review);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Gửi đánh giá thành công! Cảm ơn bạn." });
    }
}