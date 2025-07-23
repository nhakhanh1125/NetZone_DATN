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
        // Lấy Id của người dùng đang đăng nhập từ token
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
            .Include(t => t.User) // Lấy thông tin người gửi
            .Include(t => t.Responses!)
                .ThenInclude(r => r.Responder) // Lấy thông tin người phản hồi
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

        // Kiểm tra xem user có quyền xem ticket này không (chỉ user tạo hoặc admin mới được xem)
        var ticketOwner = await _context.SupportTickets.Where(t => t.Id == id).Select(t => t.UserId).FirstOrDefaultAsync();
        var isAdmin = User.IsInRole("Admin");
        if (ticketOwner != userId && !isAdmin)
        {
            return Forbid();
        }

        return Ok(ticket);
    }

    // === CÁC API DÀNH CHO ADMIN ===

    // GET: api/supporttickets/admin - Admin xem tất cả ticket, có lọc và tìm kiếm
    [HttpGet("admin")]
    [Authorize(Roles = "Admin")] // Chỉ Admin mới được dùng API này
    public async Task<ActionResult<IEnumerable<SupportTicketListDto>>> GetAllTickets([FromQuery] string? status, [FromQuery] string? sortBy, [FromQuery] string? searchTerm)
    {
        var query = _context.SupportTickets.AsQueryable();

        // Lọc theo trạng thái
        if (!string.IsNullOrEmpty(status) && status != "Tất cả")
        {
            query = query.Where(t => t.Status == status);
        }

        // Tìm kiếm
        if (!string.IsNullOrEmpty(searchTerm))
        {
            query = query.Where(t => t.Subject.Contains(searchTerm) || t.Description.Contains(searchTerm));
        }

        // Sắp xếp
        if (sortBy == "cũ nhất")
        {
            query = query.OrderBy(t => t.CreatedAt);
        }
        else // Mặc định là mới nhất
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

    // POST: api/supporttickets/{ticketId}/responses - Admin gửi phản hồi
    [HttpPost("{ticketId}/responses")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<SupportResponseDto>> PostResponse(int ticketId, SupportResponseCreateDto createDto)
    {
        var ticket = await _context.SupportTickets.FindAsync(ticketId);
        if (ticket == null) return NotFound("Không tìm thấy yêu cầu hỗ trợ.");

        var adminId = GetCurrentUserId();
        var admin = await _userManager.FindByIdAsync(adminId.ToString());

        var response = new SupportResponse
        {
            TicketId = ticketId,
            Message = createDto.Message,
            ResponderId = adminId,
            RespondedAt = DateTime.UtcNow
        };

        // Cập nhật trạng thái của ticket
        ticket.Status = "Đã trả lời";

        _context.SupportResponses.Add(response);
        await _context.SaveChangesAsync();

        // TODO: Gửi thông báo real-time đến user (nếu dùng SignalR)

        var responseDto = new SupportResponseDto
        {
            Id = response.Id,
            Message = response.Message,
            RespondedAt = response.RespondedAt,
            ResponderName = admin?.FullName
        };
        return Ok(responseDto);
    }

    // === API CHO TRANG THÔNG BÁO HỢP NHẤT CỦA USER ===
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

    [HttpPost("{ticketId}/reply")]
    [Authorize] // Yêu cầu người dùng phải đăng nhập
    public async Task<IActionResult> AddReply(int ticketId, [FromBody] SupportResponseCreateDto dto)
    {
        // 1. Lấy ID của người dùng đang gửi phản hồi từ token
        var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdString, out var userId))
        {
            return Unauthorized("Token không hợp lệ.");
        }

        // 2. Tìm yêu cầu hỗ trợ (ticket)
        var ticket = await _context.SupportTickets.FindAsync(ticketId);
        if (ticket == null)
        {
            return NotFound("Không tìm thấy yêu cầu hỗ trợ.");
        }

        // 3. KIỂM TRA QUYỀN: Chỉ chủ nhân của ticket hoặc Admin mới được trả lời
        var isAdmin = User.IsInRole("Admin") || User.IsInRole("System Administrator");
        if (ticket.UserId != userId && !isAdmin)
        {
            return Forbid("Bạn không có quyền trả lời yêu cầu hỗ trợ này.");
        }

        // 4. Tạo đối tượng phản hồi mới
        var response = new SupportResponse
        {
            TicketId = ticketId,
            Message = dto.Message,
            ResponderId = userId, // Người trả lời là người dùng hiện tại
            RespondedAt = DateTime.UtcNow
        };

        // 5. Cập nhật trạng thái của ticket (nếu người trả lời là học viên)
        if (!isAdmin)
        {
            ticket.Status = "Đã trả lời"; // Trạng thái này báo cho Admin biết người dùng đã phản hồi
        }

        _context.SupportResponses.Add(response);
        await _context.SaveChangesAsync();

        // 6. Trả về DTO của phản hồi vừa tạo để front-end cập nhật giao diện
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
}