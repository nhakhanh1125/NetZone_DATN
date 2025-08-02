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

    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext _context;
        private readonly IEmailSender _emailSender;
        private readonly ILogger<AuthController> _logger;

        // Trong AuthController:
        private readonly IWebHostEnvironment _env;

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

        [HttpGet("my-unified-schedule")]
        [Authorize] // Bất kỳ người dùng nào đã đăng nhập cũng có thể xem lịch của mình
        public async Task<ActionResult<IEnumerable<MyScheduleItemDto>>> GetMyUnifiedSchedule()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return Unauthorized("ID người dùng không hợp lệ.");
            }

            var unifiedSchedule = new List<MyScheduleItemDto>();

            // 1. Lấy tất cả LỊCH HỌC của người dùng (với vai trò là học viên)
            var courseLessons = await _context.ClassSchedules
                .Where(cs => cs.CourseClass.Registrations.Any(r => r.StudentId == userId && r.Status == "Approved"))
                .Select(cs => new MyScheduleItemDto
                {
                    EventType = "CourseLesson",
                    EventDate = cs.ScheduleDate,
                    StartTime = cs.Pattern.StartTime,
                    EndTime = cs.Pattern.EndTime,
                    Location = cs.Court.Name + " (" + cs.Court.Location + ")",
                    CourseClassName = cs.CourseClass.Name,
                    CourseName = cs.CourseClass.Course.Name,
                    CoachName = cs.Coach.FullName,
                    IsPresent = cs.Attendances
                                  .Where(a => a.StudentId == userId)
                                  .Select(a => (bool?)a.IsPresent)
                                  .FirstOrDefault()
                })
                .ToListAsync();
            unifiedSchedule.AddRange(courseLessons);

            // 2. Lấy tất cả LỊCH ĐẶT SÂN của người dùng
            var courtBookings = await _context.CourtBookings
                .Where(cb => cb.UserId == userId)
                .Select(cb => new MyScheduleItemDto
                {
                    EventType = "CourtBooking",
                    EventDate = cb.BookingDate,
                    StartTime = cb.StartTime,
                    EndTime = cb.EndTime,
                    Location = cb.Court.Name + " (" + cb.Court.Location + ")",
                    BookingStatus = cb.Status.ToString(), // Giả sử BookingStatus là một enum
                    Price = cb.Price
                })
                .ToListAsync();
            unifiedSchedule.AddRange(courtBookings);

            // Sắp xếp tất cả sự kiện theo ngày và giờ bắt đầu
            return Ok(unifiedSchedule.OrderBy(item => item.EventDate).ThenBy(item => item.StartTime));
        }
        [HttpPost("google-login")]
        public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequest req)
        {
            GoogleJsonWebSignature.ValidationSettings settings =
                new GoogleJsonWebSignature.ValidationSettings { Audience = new[] { _configuration["Google:ClientId"] } };

            GoogleJsonWebSignature.Payload payload;
            try
            {
                payload = await GoogleJsonWebSignature.ValidateAsync(req.IdToken, settings);
            }
            catch (Exception ex)
            {
                // <-- Thay vì swallow, log chi tiết và trả thông điệp
                _logger.LogError(ex, "Google token validation failed");
                return BadRequest(new { message = ex.Message });
            }

            // payload.Email, payload.Subject (Google user id), payload.Name...
            var user = await _userManager.FindByLoginAsync("Google", payload.Subject);
            if (user == null)
            {
                // Nếu chưa có, tìm theo email
                user = await _userManager.FindByEmailAsync(payload.Email);
                if (user == null)
                {
                    // Tạo user mới
                    user = new ApplicationUser
                    {
                        Email = payload.Email,
                        UserName = payload.Email,
                        FullName = payload.Name,
                        IsActive = true
                    };
                    await _userManager.CreateAsync(user);
                    if (!await _userManager.IsInRoleAsync(user, "Student"))
                    {
                        await _userManager.AddToRoleAsync(user, "Student");
                    }
                }
                // Gắn login provider Google
                await _userManager.AddLoginAsync(user, new UserLoginInfo("Google", payload.Subject, "Google"));
            }
            if (!await _userManager.IsInRoleAsync(user, "Student"))
            {
                await _userManager.AddToRoleAsync(user, "Student");
            }
            // Lấy role, generate JWT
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
        public class TokenResponse
        {
            public string? Token { get; set; }
            public string? Username { get; set; }
            public string? UserId { get; set; }
            public string? Role { get; set; } // Bắt buộc phải có để hoạt động
        }
        public class GoogleLoginRequest
        {
            public string IdToken { get; set; }
        }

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
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var user = await GetCurrentUserAsync();
            if (user == null) return Unauthorized();

            // cập nhật các trường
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

        [Authorize]
        [HttpPost("upload-avatar")]
        public async Task<IActionResult> UploadAvatar(IFormFile avatar)
        {
            if (avatar == null || avatar.Length == 0)
                return BadRequest(new { message = "Chưa chọn file." });

            var user = await GetCurrentUserAsync();
            if (user == null) return Unauthorized();

            var uploads = Path.Combine(_env.WebRootPath, "uploads", "avatars");
            Directory.CreateDirectory(uploads);
            var ext = Path.GetExtension(avatar.FileName);
            var fileName = $"{user.Id}{ext}";
            var path = Path.Combine(uploads, fileName);

            using var stream = new FileStream(path, FileMode.Create);
            await avatar.CopyToAsync(stream);

            user.AvatarUrl = $"/uploads/avatars/{fileName}";
            await _userManager.UpdateAsync(user);

            return Ok(new { AvatarUrl = user.AvatarUrl });
        }

        // helper lấy user hiện tại
        private Task<ApplicationUser> GetCurrentUserAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return _userManager.FindByIdAsync(userId);
        }

        // DTOs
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
            [Phone] public string PhoneNumber { get; set; }
            [Required] public string Gender { get; set; }
            [Required] public DateTime? DateOfBirth { get; set; }
            public string AvatarUrl { get; set; }
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterModel model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // Tạo user mới từ model đăng ký
            var user = new ApplicationUser
            {

                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName,
                DateOfBirth = model.DateOfBirth,
                Gender = model.Gender,
                PhoneNumber = model.PhoneNumber  // Gán số điện thoại
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                // Trả về lỗi nếu đăng ký thất bại
                return BadRequest(result.Errors);
            }

            await _userManager.AddToRoleAsync(user, "Student");

            return Ok(new { message = "Đăng ký thành công!" });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginModel model)
        {
            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
                return Unauthorized(new { message = "Sai email hoặc mật khẩu!" });
            if (!user.IsActive)
            {
                return Unauthorized(new { message = "Tài khoản của bạn đã bị khóa." });
            }
            var result = await _signInManager.PasswordSignInAsync(user, model.Password, false, false);
            if (!result.Succeeded)
                return Unauthorized(new { message = "Sai email hoặc mật khẩu!" });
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


        private string GenerateJwtToken(ApplicationUser user, string roleName)
        {
            var claims = new[]
            {
        new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(JwtRegisteredClaimNames.Email, user.Email),
        new Claim("FullName", user.FullName),
        new Claim(ClaimTypes.Role, roleName)
    };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        // Lấy thông tin cá nhân của user hiện tại
        // DTO để trả về thông tin profile
    

        // Đổi mật khẩu
        [HttpPost("changepassword")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordModel model)
        {
            Console.WriteLine("changePass called");
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (model.NewPassword != model.ConfirmPassword)
                return BadRequest(new { message = "Mật khẩu mới và xác nhận mật khẩu không khớp." });

            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == null)
                return Unauthorized();
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return NotFound();

            var result = await _userManager.ChangePasswordAsync(user, model.OldPassword, model.NewPassword);
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok(new { message = "Mật khẩu đã được thay đổi thành công." });
        }
        //[Authorize]
        //[HttpGet("me")]
        //public async Task<ActionResult<PersonalInfoDto>> GetPersonalInfo()
        //{
        //    var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);

        //    if (!Guid.TryParse(userIdString, out var userId))
        //    {
        //        return BadRequest("Invalid user ID.");
        //    }

        //    var user = await _context.Users
        //        .FirstOrDefaultAsync(u => u.Id == userId);

        //    if (user == null)
        //    {
        //        return NotFound("User not found.");
        //    }


        //    return Ok();
        //}

        //[HttpPut("me")]
        //public async Task<IActionResult> UpdatePersonalInfo(PersonalInfoDto dto)
        //{
        //    var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);

        //    if (!Guid.TryParse(userIdString, out var userId))
        //    {
        //        return BadRequest("Invalid user ID.");
        //    }

        //    var user = await _context.Users
        //        .FirstOrDefaultAsync(u => u.Id == userId);

        //    if (user == null)
        //    {
        //        return NotFound("User not found.");
        //    }

        //    user.FullName = dto.FullName;
        //    user.DateOfBirth = dto.DateOfBirth;


        //    if (user.Email != dto.Email)
        //        user.Email = dto.Email;





        //        await _context.SaveChangesAsync();
        //        return NoContent();
        //    }
        [HttpPost("forgot-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto forgotPasswordDto)
        {
            var user = await _userManager.FindByEmailAsync(forgotPasswordDto.Email);
            if (user == null)
            {
                return Ok(new { message = "Nếu email của bạn tồn tại trong hệ thống, chúng tôi đã gửi một link để reset mật khẩu." });
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = HttpUtility.UrlEncode(token);

            var resetLink = $"https://localhost:7263/reset-password?email={user.Email}&token={encodedToken}";

            await _emailSender.SendEmailAsync(
                forgotPasswordDto.Email,
                "Yêu cầu reset mật khẩu",
                $"Vui lòng reset mật khẩu của bạn bằng cách <a href='{resetLink}'>nhấn vào đây</a>.");

            return Ok(new { message = "Nếu email của bạn tồn tại trong hệ thống, chúng tôi đã gửi một link để reset mật khẩu." });
        }

        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto resetPasswordDto)
        {
            var user = await _userManager.FindByEmailAsync(resetPasswordDto.Email);
            if (user == null)
            {
                return BadRequest(new { message = "Yêu cầu không hợp lệ." });
            }

            // SỬA LỖI: Bỏ dòng giải mã token ở đây.
            // var decodedToken = HttpUtility.UrlDecode(resetPasswordDto.Token);

            // Dùng token trực tiếp từ DTO vì Blazor đã tự động giải mã nó.
            var result = await _userManager.ResetPasswordAsync(user, resetPasswordDto.Token, resetPasswordDto.Password);

            if (result.Succeeded)
            {
                return Ok(new { message = "Mật khẩu của bạn đã được reset thành công." });
            }

            // Trả về lỗi cụ thể từ Identity để dễ debug hơn (nếu muốn)
            // Ví dụ: "Invalid token."
            return BadRequest(result.Errors);
        }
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
