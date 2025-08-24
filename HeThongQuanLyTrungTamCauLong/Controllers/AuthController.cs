using Google.Apis.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using NETZONE_BackEnd.Data;
using NETZONE_Shared.DTOs;
using NETZONE_Shared.Models;
using Newtonsoft.Json;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Web;

namespace ASM.API.Controllers
{
    // Route mặc định sẽ là: /api/auth
    [Route("api/[controller]")]
    [ApiController] // Kích hoạt các tính năng hữu ích: binding tự động, trả 400 khi ModelState invalid...
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;         // quản lý user (create, find, roles...)
        private readonly SignInManager<ApplicationUser> _signInManager;     // xử lý đăng nhập, password check
        private readonly IConfiguration _configuration;                     // đọc cấu hình (Jwt, Google client id...)
        private readonly ApplicationDbContext _context;                     // EF DbContext cho truy vấn dữ liệu domain
        private readonly IEmailSender _emailSender;                         // service gửi email (forgot password...)
        private readonly ILogger<AuthController> _logger;                   // logging

        // Trong AuthController dùng để lưu file (avatar...) vào wwwroot
        private readonly IWebHostEnvironment _env;

        // Constructor: ASP.NET Core sẽ inject các service này khi tạo controller
        public AuthController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IConfiguration configuration,
            ApplicationDbContext context,
            IWebHostEnvironment environment,
            IEmailSender emailSender,
            ILogger<AuthController> logger)     // ← inject IWebHostEnvironment
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _configuration = configuration;
            _context = context;
            _env = environment;           // ← gán vào field
            _emailSender = emailSender;
            _logger = logger;
        }

        // ===========================
        //  Endpoint: My unified schedule
        //  GET /api/auth/my-unified-schedule
        //  Yêu cầu Authorization (JWT Bearer)
        // ===========================
        [HttpGet("my-unified-schedule")]
        [Authorize]
        public async Task<ActionResult<IEnumerable<MyScheduleItemDto>>> GetMyUnifiedSchedule()
        {
            // Lấy claim userId (được gán khi tạo JWT)
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            {
                // Nếu không có claim hoặc claim không phải GUID -> 401
                return Unauthorized("ID người dùng không hợp lệ.");
            }

            var unifiedSchedule = new List<MyScheduleItemDto>();

            // 1) Lấy lịch học (Course lesson)
            // - Chúng ta lọc ClassSchedules mà user có registration trạng thái "Approved".
            // - Dùng projection (Select) để chỉ lấy các trường cần thiết (tránh trả toàn bộ entity).
            var courseLessons = await _context.ClassSchedules
                .Where(cs => cs.CourseClass.Registrations.Any(r => r.StudentId == userId && r.Status == "Approved"))
                .Select(cs => new MyScheduleItemDto
                {
                    EventType = "CourseLesson",
                    EventDate = cs.ScheduleDate,
                    StartTime = cs.StartTime,
                    EndTime = cs.EndTime,
                    // Cẩn thận: Court có thể null trong dữ liệu thực tế => có thể cần ?.
                    Location = cs.Court.Name + " (" + cs.Court.Location + ")",
                    CourseClassName = cs.CourseClass.Name,
                    CourseName = cs.CourseClass.Course.Name,
                    CoachName = cs.Coach.FullName,
                    // Lấy trạng thái điểm danh nếu có, cast về bool? để có thể nhận null
                    IsPresent = cs.Attendances
                                  .Where(a => a.StudentId == userId)
                                  .Select(a => (bool?)a.IsPresent)
                                  .FirstOrDefault()
                })
                .ToListAsync();

            unifiedSchedule.AddRange(courseLessons);

            // 2) Lấy lịch đặt sân (Court bookings)
            var courtBookings = await _context.CourtBookings
                .Where(cb => cb.UserId == userId)
                .Select(cb => new MyScheduleItemDto
                {
                    EventType = "CourtBooking",
                    EventDate = cb.BookingDate,
                    StartTime = cb.StartTime,
                    EndTime = cb.EndTime,
                    Location = cb.Court.Name + " (" + cb.Court.Location + ")",
                    BookingStatus = cb.Status.ToString(), // Nếu Status là enum, ToString() trả tên enum
                    Price = cb.Price
                })
                .ToListAsync();

            unifiedSchedule.AddRange(courtBookings);

            // Sắp xếp theo ngày rồi theo thời gian bắt đầu
            return Ok(unifiedSchedule.OrderBy(item => item.EventDate).ThenBy(item => item.StartTime));
        }

        // ===========================
        // Google Login
        // POST /api/auth/google-login
        // Frontend sẽ gửi lên idToken thu được từ Google Sign-In
        // ===========================
        [HttpPost("google-login")]
        public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequest req)
        {
            // Tạo settings để kiểm tra audience (client id) token
            GoogleJsonWebSignature.ValidationSettings settings =
                new GoogleJsonWebSignature.ValidationSettings { Audience = new[] { _configuration["Google:ClientId"] } };

            GoogleJsonWebSignature.Payload payload;
            try
            {
                // ValidateAsync sẽ đảm bảo token là do Google phát hành và audience khớp
                payload = await GoogleJsonWebSignature.ValidateAsync(req.IdToken, settings);
            }
            catch (Exception ex)
            {
                // Log chi tiết để debug. Trả về BadRequest cho frontend biết token không hợp lệ.
                _logger.LogError(ex, "Google token validation failed");
                return BadRequest(new { message = ex.Message });
            }

            // payload chứa thông tin user từ Google (Email, Subject (Google user id), Name...)
            // Tìm user theo external login provider (provider: Google, providerKey: payload.Subject)
            var user = await _userManager.FindByLoginAsync("Google", payload.Subject);
            if (user == null)
            {
                // Nếu chưa có external login, thử tìm user theo email (trường hợp user đã đăng ký bằng email/password)
                user = await _userManager.FindByEmailAsync(payload.Email);
                if (user == null)
                {
                    // Tạo user mới nếu chưa tồn tại
                    user = new ApplicationUser
                    {
                        Email = payload.Email,
                        UserName = payload.Email,
                        FullName = payload.Name,
                        IsActive = true
                    };

                    // Tạo user trong Identity
                    await _userManager.CreateAsync(user);

                    // Gán role mặc định (Student) nếu cần
                    if (!await _userManager.IsInRoleAsync(user, "Student"))
                    {
                        await _userManager.AddToRoleAsync(user, "Student");
                    }
                }

                // Gắn external login (Google) vào user
                await _userManager.AddLoginAsync(user, new UserLoginInfo("Google", payload.Subject, "Google"));
            }

            // Đảm bảo user có role Student (cập nhật nếu chưa có)
            if (!await _userManager.IsInRoleAsync(user, "Student"))
            {
                await _userManager.AddToRoleAsync(user, "Student");
            }

            // Lấy role và tạo JWT để trả về cho client
            var roles = await _userManager.GetRolesAsync(user);
            var token = GenerateJwtToken(user, roles.FirstOrDefault() ?? "");

            return Ok(new TokenResponse
            {
                Token = token,
                Role = roles.FirstOrDefault(),
                Username = user.UserName,
                UserId = user.Id.ToString()
            });
        }

        // Response model trả cho frontend sau khi login
        public class TokenResponse
        {
            public string? Token { get; set; }
            public string? Username { get; set; }
            public string? UserId { get; set; }
            public string? Role { get; set; } // Một role mẫu (nếu bạn cần nhiều role, cân nhắc trả mảng)
        }

        // DTO cho request Google Login
        public class GoogleLoginRequest
        {
            public string IdToken { get; set; }
        }

        // ===========================
        // Profile endpoints
        // GET /api/auth/profile
        // PUT /api/auth/update-profile
        // ===========================
        [Authorize]
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            var user = await GetCurrentUserAsync();
            if (user == null) return Unauthorized();

            var roles = await _userManager.GetRolesAsync(user);
            return Ok(new UserProfileDto
            {
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Gender = user.Gender,
                DateOfBirth = user.DateOfBirth,
                AvatarUrl = user.AvatarUrl
            });
        }

        [Authorize]
        [HttpPut("update-profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileModel model)
        {
            // ApiController sẽ tự validate model giữ nguyên - nhưng vẫn kiểm tra lại cho chắc
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var user = await GetCurrentUserAsync();
            if (user == null) return Unauthorized();

            // Cập nhật các trường cho user
            user.FullName = model.FullName;
            user.PhoneNumber = model.PhoneNumber;
            user.Gender = model.Gender;
            user.DateOfBirth = model.DateOfBirth;
            user.AvatarUrl = model.AvatarUrl;

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok(new { message = "Cập nhật hồ sơ thành công." });
        }

        // ===========================
        // Upload avatar
        // POST /api/auth/upload-avatar
        // ===========================
        [Authorize]
        [HttpPost("upload-avatar")]
        public async Task<IActionResult> UploadAvatar(IFormFile? avatar)
        {
            // Kiểm tra file đầu vào
            if (avatar == null || avatar.Length == 0)
                return BadRequest(new { message = "Chưa chọn file." });

            var user = await GetCurrentUserAsync();
            if (user == null) return Unauthorized();

            // Lưu file vào wwwroot/uploads/avatars
            // Lưu ý: _env.WebRootPath có thể null trong môi trường test
            var uploads = Path.Combine(_env.WebRootPath, "uploads", "avatars");
            Directory.CreateDirectory(uploads);

            // Lấy phần mở rộng, tạo fileName theo userId (bạn có thể thêm random hoặc timestamp để tránh cache/ghi đè)
            var ext = Path.GetExtension(avatar.FileName);
            var fileName = $"{user.Id}{ext}";
            var path = Path.Combine(uploads, fileName);

            using var stream = new FileStream(path, FileMode.Create);
            await avatar.CopyToAsync(stream);

            // Cập nhật đường dẫn avatar (static file) để frontend có thể truy cập
            user.AvatarUrl = $"/uploads/avatars/{fileName}";
            await _userManager.UpdateAsync(user);

            return Ok(new { AvatarUrl = user.AvatarUrl });
        }

        // ===========================
        // Helper: lấy ApplicationUser hiện tại từ claim
        // ===========================
        private Task<ApplicationUser> GetCurrentUserAsync()
        {
            // ClaimTypes.NameIdentifier mình đã thêm vào token khi sinh (thường là user.Id)
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return _userManager.FindByIdAsync(userId);
        }

        // ===========================
        // DTOs cho profile
        // ===========================
        public class UserProfileDto
        {
            public string FullName { get; set; }
            public string Email { get; set; }
            public string PhoneNumber { get; set; }
            public string Gender { get; set; }
            public DateTime? DateOfBirth { get; set; }
            public string AvatarUrl { get; set; }
        }

        public class UpdateProfileModel
        {
            [Required] public string FullName { get; set; }
            [Required][EmailAddress] public string Email { get; set; }
            [Phone] public string? PhoneNumber { get; set; }
            [Required] public string? Gender { get; set; }
            [Required] public DateTime? DateOfBirth { get; set; }
            public string? AvatarUrl { get; set; }
        }

        // ===========================
        // Register (Đăng ký)
        // POST /api/auth/register
        // ===========================
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterModel model)
        {
            // ModelState đã được ApiController tự kiểm tra, nhưng kiểm tra lại là an toàn
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // Tạo user ApplicationUser từ input
            var user = new ApplicationUser
            {
                UserName = model.Email, // dùng email làm username ở ví dụ này
                Email = model.Email,
                FullName = model.FullName,
                DateOfBirth = model.DateOfBirth,
                Gender = model.Gender,
                PhoneNumber = model.PhoneNumber
            };

            // Tạo user cùng password (Identity sẽ hash password và lưu vào DB)
            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                // Nếu có lỗi (email trùng, password không đủ mạnh...), trả error cho frontend xử lý
                return BadRequest(result.Errors);
            }

            // Gán role mặc định (Student) - đảm bảo role này đã được seed trong DB
            await _userManager.AddToRoleAsync(user, "Student");

            return Ok(new { message = "Đăng ký thành công!" });
        }

        // ===========================
        // Login (Đăng nhập)
        // POST /api/auth/login
        // ===========================
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginModel model)
        {
            // Tìm user theo email
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
                return Unauthorized(new { message = "Sai email hoặc mật khẩu!" });

            // Nếu có cờ IsActive trong ApplicationUser để khóa tài khoản
            if (!user.IsActive)
            {
                return Unauthorized(new { message = "Tài khoản của bạn đã bị khóa." });
            }

            // PasswordSignInAsync sẽ kiểm tra password và (mặc định) thiết lập cookie auth
            // Nếu bạn dùng JWT thuần và không muốn cookie, bạn có thể dùng CheckPasswordSignInAsync
            var result = await _signInManager.PasswordSignInAsync(user, model.Password, false, false);
            if (!result.Succeeded)
                return Unauthorized(new { message = "Sai email hoặc mật khẩu!" });

            // Lấy role (nếu có) và sinh JWT
            var roles = await _userManager.GetRolesAsync(user);
            var roleName = roles.FirstOrDefault() ?? "";
            var token = GenerateJwtToken(user, roleName);

            return Ok(new
            {
                token,
                role = roleName,
                username = user.UserName,
                userId = user.Id
            });

        }

        // ===========================
        // Generate JWT token
        // - Chứa các claim cần thiết (sub/nameidentifier/email/fullname/role)
        // - Ký bằng symmetric key đọc từ configuration
        // ===========================
        private string GenerateJwtToken(ApplicationUser user, string roleName)
        {
            var claims = new[]
            {
                // JwtRegisteredClaimNames.Sub thường dùng để lưu subject (user id)
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                // ClaimTypes.NameIdentifier cũng là user id; đảm bảo middleware tìm thấy NameIdentifier
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim("FullName", user.FullName ?? string.Empty),
                // Nếu user có nhiều role, nên thêm nhiều claim ClaimTypes.Role thay vì chỉ 1
                new Claim(ClaimTypes.Role, roleName)
            };

            // Lấy secret key từ cấu hình (không commit key vào mã nguồn)
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            // TODO: Rất quan trọng: Thời hạn token hiện là 10 năm (AddYears(10)) — KHÔNG NÊN.
            // Nên đặt ngắn (ví dụ 15 phút) và implement refresh token (luôn an toàn hơn).
            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddYears(10),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        // ===========================
        // Change password
        // POST /api/auth/changepassword
        // NOTE: Action này NÊN có [Authorize] để bảo vệ (hiện code gốc thiếu attribute)
        // ===========================
        [HttpPost("changepassword")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordModel model)
        {
            Console.WriteLine("changePass called");
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // Kiểm tra confirm
            if (model.NewPassword != model.ConfirmPassword)
                return BadRequest(new { message = "Mật khẩu mới và xác nhận mật khẩu không khớp." });

            // Lấy userId từ claim (phải có token JWT khi gọi API này)
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
                return Unauthorized();
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return NotFound();

            // Identity sẽ kiểm tra oldPassword đúng/sai và đổi password
            var result = await _userManager.ChangePasswordAsync(user, model.OldPassword, model.NewPassword);
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok(new { message = "Mật khẩu đã được thay đổi thành công." });
        }

        // ===========================
        // Forgot password (gửi email chứa reset token)
        // POST /api/auth/forgot-password
        // ===========================
        [HttpPost("forgot-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto forgotPasswordDto)
        {
            // Tìm user theo email
            var user = await _userManager.FindByEmailAsync(forgotPasswordDto.Email);
            if (user == null)
            {
                // Trả thông điệp mơ hồ để tránh reveal việc email tồn tại trong hệ thống
                return Ok(new { message = "Nếu email của bạn tồn tại trong hệ thống, chúng tôi đã gửi một link để reset mật khẩu." });
            }

            // Tạo token reset (Identity sẽ tạo token an toàn)
            var token = await _userManager.GeneratePasswordResetTokenAsync(user); // tạo ra token an toàn,  sẽ đc gửi qua email 
            var encodedToken = HttpUtility.UrlEncode(token); // URL encode trước khi chèn vào query string

            // Link frontend sẽ mở trang reset-password và gửi token + email về API reset
            var resetLink = $"https://localhost:7263/reset-password?email={user.Email}&token={encodedToken}";

            // Gửi email HTML - sử dụng IEmailSender (bạn nên kiểm tra provider SMTP config trong appsettings)
            await _emailSender.SendEmailAsync(
                forgotPasswordDto.Email,
                "Yêu cầu đặt lại mật khẩu",
                $@"
        <h2>Xin chào!</h2>
        <p>Chúng tôi đã nhận được yêu cầu đặt lại mật khẩu cho tài khoản của bạn.</p>
        <p>Để đảm bảo an toàn, bạn cần nhấn vào liên kết bên dưới để đặt lại mật khẩu:</p>
        <p>
            <a href='{resetLink}' style='display:inline-block;padding:10px 20px;background-color:#4CAF50;color:#fff;text-decoration:none;border-radius:5px;'>
                Đặt lại mật khẩu ngay
            </a>
        </p>
        <p>Nếu nút trên không hoạt động, vui lòng sao chép và dán đường dẫn sau vào trình duyệt của bạn:</p>
        <p style='color:#4CAF50;'>{resetLink}</p>
        <p><strong>Lưu ý bảo mật:</strong></p>
        <ul>
            <li>Liên kết này chỉ có hiệu lực trong vòng <strong>30 phút</strong>.</li>
            <li>Nếu bạn không yêu cầu đặt lại mật khẩu, vui lòng bỏ qua email này.</li>
            <li>Không chia sẻ liên kết này với bất kỳ ai để đảm bảo an toàn cho tài khoản của bạn.</li>
        </ul>
        <hr>
        <p>Cảm ơn bạn đã sử dụng dịch vụ của chúng tôi!</p>
        <p><em>Đây là email tự động, vui lòng không trả lời email này.</em></p> ");

            return Ok(new { message = "Nếu email của bạn tồn tại trong hệ thống, chúng tôi đã gửi một link để reset mật khẩu." });
        }

        // ===========================
        // Reset password
        // POST /api/auth/reset-password
        // ===========================
        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto resetPasswordDto)
        {
            var user = await _userManager.FindByEmailAsync(resetPasswordDto.Email);
            if (user == null)
            {
                return BadRequest(new { message = "Yêu cầu không hợp lệ." });
            }

            // NOTE: Ở đây code không UrlDecode token vì giả định frontend đã decode khi gửi
            // Nếu frontend gửi encoded token, bạn cần HttpUtility.UrlDecode(resetPasswordDto.Token)
            var result = await _userManager.ResetPasswordAsync(user, resetPasswordDto.Token, resetPasswordDto.Password);

            if (result.Succeeded)
            {
                return Ok(new { message = "Mật khẩu của bạn đã được reset thành công." });
            }

            // Nếu token sai/hết hạn, Identity trả result.Errors (ví dụ: Invalid token)
            return BadRequest(result.Errors);
        }

        // DTOs cho Forgot/Reset
        public class ForgotPasswordDto
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; }
        }
        public class ResetPasswordDto
        {
            [Required]
            [EmailAddress]
            public string Email { get; set; }

            [Required]
            public string Token { get; set; }

            [Required]
            [StringLength(100, MinimumLength = 6)]
            public string Password { get; set; }
        }
    }
}
