using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;
using NETZONE_Shared.Models;
using System.Security.Claims;

[Route("api/[controller]")]
[ApiController]
[Authorize] // Yêu cầu người dùng phải đăng nhập để truy cập
public class SupportTicketsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public SupportTicketsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    private Guid GetCurrentUserId()
    {
        return Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }

    // === CÁC API DÀNH CHO NGƯỜI DÙNG ===

    // GET: api/supporttickets/mytickets - Lấy danh sách các ticket của tôi
    [HttpGet("mytickets")]
    public async Task<ActionResult<IEnumerable<SupportTicketListDto>>> GetMyTickets()
    {
        var userId = GetCurrentUserId();
        var tickets = await _context.SupportTickets
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new SupportTicketListDto
            {
                Id = t.Id,
                Subject = t.Subject,
                Status = t.Status,
                CreatedAt = t.CreatedAt,
                ResponseCount = t.Responses!.Count()
            })
            .ToListAsync();

        return Ok(tickets);
    }

    // POST: api/supporttickets - Tạo một ticket mới
    [HttpPost]
    public async Task<ActionResult<SupportTicket>> CreateTicket(SupportTicketCreateDto createDto)
    {
        var userId = GetCurrentUserId();
        var ticket = new SupportTicket
        {
            Subject = createDto.Subject,
            Description = createDto.Description,
            UserId = userId,
            CreatedAt = DateTime.UtcNow,
            Status = "Mới" // Trạng thái ban đầu
        };

        _context.SupportTickets.Add(ticket);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetTicketDetails), new { id = ticket.Id }, ticket);
    }

    // GET: api/supporttickets/{id} - User xem chi tiết ticket của mình
    [HttpGet("{id}")]
    public async Task<ActionResult<SupportTicketDetailsDto>> GetTicketDetails(int id)
    {
        var userId = GetCurrentUserId();
        var ticket = await _context.SupportTickets
            .Include(t => t.User)
            .Include(t => t.Responses!)
                .ThenInclude(r => r.Responder)
            .Where(t => t.Id == id)
            .Select(t => new SupportTicketDetailsDto
            {
                Id = t.Id,
                Subject = t.Subject,
                Description = t.Description,
                Status = t.Status,
                CreatedAt = t.CreatedAt,
                RequesterName = t.User.FullName,
                Responses = t.Responses!.Select(r => new SupportResponseDto
                {
                    Id = r.Id,
                    Message = r.Message,
                    RespondedAt = r.RespondedAt,
                    ResponderName = r.Responder.FullName
                }).OrderBy(r => r.RespondedAt).ToList()
            })
            .FirstOrDefaultAsync();

        if (ticket == null) return NotFound();

        // ✅ THAY ĐỔI 1: Cho phép cả Admin và Employee xem ticket
        var ticketOwnerId = await _context.SupportTickets.Where(t => t.Id == id).Select(t => t.UserId).FirstOrDefaultAsync();
        var isStaff = User.IsInRole("Admin") || User.IsInRole("Employee");
        if (ticketOwnerId != userId && !isStaff)
        {
            return Forbid();
        }

        return Ok(ticket);
    }

    // === CÁC API DÀNH CHO ADMIN VÀ NHÂN VIÊN ===

    // GET: api/supporttickets/admin - Admin và Employee xem tất cả ticket
    [HttpGet("admin")]
    [Authorize(Roles = "Admin,Employee")]
    public async Task<ActionResult<IEnumerable<SupportTicketListDto>>> GetAllTickets([FromQuery] string? status, [FromQuery] string? sortBy, [FromQuery] string? searchTerm)
    {
        var query = _context.SupportTickets.AsQueryable();

        if (!string.IsNullOrEmpty(status) && status != "Tất cả")
        {
            query = query.Where(t => t.Status == status);
        }

        if (!string.IsNullOrEmpty(searchTerm))
        {
            query = query.Where(t => t.Subject.Contains(searchTerm) || t.Description.Contains(searchTerm));
        }

        if (sortBy == "cũ nhất")
        {
            query = query.OrderBy(t => t.CreatedAt);
        }
        else
        {
            query = query.OrderByDescending(t => t.CreatedAt);
        }

        var tickets = await query
            .Select(t => new SupportTicketListDto
            {
                Id = t.Id,
                Subject = t.Subject,
                Status = t.Status,
                CreatedAt = t.CreatedAt,
                ResponseCount = t.Responses!.Count()
            })
            .ToListAsync();

        return Ok(tickets);
    }

    // POST: api/supporttickets/{ticketId}/responses - Admin và Employee gửi phản hồi
    [HttpPost("{ticketId}/responses")]
    [Authorize(Roles = "Admin,Employee")]
    public async Task<ActionResult<SupportResponseDto>> PostResponse(int ticketId, SupportResponseCreateDto createDto)
    {
        var ticket = await _context.SupportTickets.FindAsync(ticketId);
        if (ticket == null) return NotFound("Không tìm thấy yêu cầu hỗ trợ.");

        var staffId = GetCurrentUserId();
        var staffMember = await _userManager.FindByIdAsync(staffId.ToString());

        var response = new SupportResponse
        {
            TicketId = ticketId,
            Message = createDto.Message,
            ResponderId = staffId,
            RespondedAt = DateTime.UtcNow
        };

        ticket.Status = "Đã trả lời";

        _context.SupportResponses.Add(response);
        await _context.SaveChangesAsync();

        var responseDto = new SupportResponseDto
        {
            Id = response.Id,
            Message = response.Message,
            RespondedAt = response.RespondedAt,
            ResponderName = staffMember?.FullName
        };
        return Ok(responseDto);
    }

    // POST: api/supporttickets/{ticketId}/reply - User, Admin, và Employee có thể trả lời
    [HttpPost("{ticketId}/reply")]
    [Authorize]
    public async Task<IActionResult> AddReply(int ticketId, [FromBody] SupportResponseCreateDto dto)
    {
        // 1. Lấy thông tin người dùng hiện tại
        var userId = GetCurrentUserId();

        // 2. Tìm ticket và kiểm tra
        var ticket = await _context.SupportTickets.FindAsync(ticketId);
        if (ticket == null)
        {
            return NotFound("Không tìm thấy yêu cầu hỗ trợ.");
        }

        // Ngăn không cho trả lời ticket đã đóng
        if (ticket.Status == "Đã đóng")
        {
            return BadRequest("Yêu cầu này đã được đóng và không thể trả lời thêm.");
        }

        // 3. Kiểm tra quyền trả lời
        var isStaff = User.IsInRole("Admin") || User.IsInRole("Employee");
        if (ticket.UserId != userId && !isStaff)
        {
            return Forbid("Bạn không có quyền trả lời yêu cầu hỗ trợ này.");
        }

        // 4. Cập nhật trạng thái một cách logic
        if (isStaff)
        {
            // Nếu nhân viên trả lời, trạng thái là "Đã trả lời"
            ticket.Status = "Đã trả lời";
        }
        else
        {
            // Nếu học viên trả lời, trạng thái quay về "Mới" hoặc "Chờ phản hồi"
            // để báo cho Admin biết họ cần xem lại.
            ticket.Status = "Mới"; // Hoặc bạn có thể dùng "Khách hàng phản hồi"
        }

        // 5. Tạo và lưu phản hồi mới
        var response = new SupportResponse
        {
            TicketId = ticketId,
            Message = dto.Message,
            ResponderId = userId,
            RespondedAt = DateTime.UtcNow
        };
        _context.SupportResponses.Add(response);

        // Lưu tất cả thay đổi (cả trạng thái ticket và phản hồi mới)
        await _context.SaveChangesAsync();

        // 6. Trả về thông tin phản hồi vừa tạo
        var user = await _userManager.FindByIdAsync(userId.ToString());
        var responseDto = new SupportResponseDto
        {
            Id = response.Id,
            Message = response.Message,
            RespondedAt = response.RespondedAt,
            ResponderName = user?.FullName
        };

        return Ok(responseDto);
    }

    // API hợp nhất thông báo cho người dùng (giữ nguyên)
    [HttpGet("mynotifications")]
    public async Task<ActionResult<IEnumerable<UnifiedNotificationDto>>> GetMyUnifiedNotifications()
    {
        var userId = GetCurrentUserId();
        var unifiedList = new List<UnifiedNotificationDto>();

        // 1. Lấy thông báo chung
        var generalNotifications = await _context.UserNotifications
            .Include(un => un.Notification)
            .Where(un => un.UserId == userId)
            .Select(un => new UnifiedNotificationDto
            {
                Type = "Thông báo",
                Title = un.Notification.Title,
                PreviewContent = un.Notification.Message,
                Date = un.Notification.CreatedAt,
                IsRead = un.IsRead,
                Link = $"/notifications/{un.NotificationId}" // Ví dụ
            }).ToListAsync();

        unifiedList.AddRange(generalNotifications);

        // 2. Lấy các phản hồi hỗ trợ
        var supportResponses = await _context.SupportResponses
            .Include(sr => sr.Ticket)
            .Where(sr => sr.Ticket.UserId == userId) // Phản hồi cho ticket của tôi
            .Select(sr => new UnifiedNotificationDto
            {
                Type = "Phản hồi Hỗ trợ",
                Title = $"Re: {sr.Ticket.Subject}",
                PreviewContent = sr.Message,
                Date = sr.RespondedAt,
                IsRead = false, // Cần một cơ chế để đánh dấu đã đọc
                Link = $"/support/tickets/{sr.TicketId}"
            }).ToListAsync();

        unifiedList.AddRange(supportResponses);

        // 3. Sắp xếp tất cả theo ngày mới nhất
        var sortedList = unifiedList.OrderByDescending(n => n.Date).ToList();

        return Ok(sortedList);
    }
}