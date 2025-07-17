//using NETZONE_BackEnd.Data;
//using NETZONE_Shared.DTO;
//using NETZONE_Shared.Models;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
//using System.Linq;
//using NETZONE_Shared.DTOs;

//// Sửa đổi Route từ "[controller]" thành "membershippackages"
//[Route("api/membershippackages")]
//[ApiController]
//public class MembershipPackageController : ControllerBase
//{
//    private readonly ApplicationDbContext _context;

//    public MembershipPackageController(ApplicationDbContext context)
//    {
//        _context = context;
//    }

//    // GET: api/membershippackages
//    // Phương thức này giờ sẽ nhận các tham số 'search', 'minPrice', 'maxPrice' và 'isActive' từ query string
//    [HttpGet]
//    public async Task<ActionResult<IEnumerable<MembershipPackageListDto>>> GetAll(
//        [FromQuery] string? search = null,          // Tham số tìm kiếm theo tên/mô tả
//        [FromQuery] decimal? minPrice = null,       // Tham số lọc giá tối thiểu
//        [FromQuery] decimal? maxPrice = null,       // Tham số lọc giá tối đa
//        [FromQuery] bool? isActive = null)          // Tham số lọc trạng thái hoạt động/ngừng hoạt động
//    {
//        var query = _context.MembershipPackages.AsNoTracking();

//        // LOGIC TÌM KIẾM: Nếu có từ khóa tìm kiếm, áp dụng bộ lọc
//        if (!string.IsNullOrWhiteSpace(search))
//        {
//            query = query.Where(p => p.Name.Contains(search) || // Tìm kiếm theo tên gói
//                                     (p.Description != null && p.Description.Contains(search))); // Tìm kiếm theo mô tả (kiểm tra null cho Description)
//        }

//        // LOGIC LỌC GIÁ TỐI THIỂU: Nếu có giá tối thiểu, áp dụng bộ lọc
//        if (minPrice.HasValue)
//        {
//            query = query.Where(p => p.Price >= minPrice.Value);
//        }

//        // LOGIC LỌC GIÁ TỐI ĐA: Nếu có giá tối đa, áp dụng bộ lọc
//        if (maxPrice.HasValue)
//        {
//            query = query.Where(p => p.Price <= maxPrice.Value);
//        }

//        // LOGIC LỌC TRẠNG THÁI: Nếu có trạng thái isActive, áp dụng bộ lọc
//        if (isActive.HasValue)
//        {
//            query = query.Where(p => p.IsActive == isActive.Value);
//        }

//        var packages = await query
//            .Select(p => new MembershipPackageListDto
//            {
//                Id = p.Id,
//                Name = p.Name,
//                Price = p.Price,
//                DurationMonths = p.DurationMonths,
//                BonusPoints = p.BonusPoints ?? 0,
//                IsActive = p.IsActive // <-- RẤT QUAN TRỌNG: Đảm bảo Select thuộc tính IsActive
//            })
//            .ToListAsync();

//        return Ok(packages);
//    }

//    // GET: api/membershippackages/5
//    [HttpGet("{id}")]
//    public async Task<ActionResult<MembershipPackageDetailsDto>> GetById(int id)
//    {
//        try
//        {
//            var package = await _context.MembershipPackages
//                .Include(p => p.Benefits)
//                .AsNoTracking()
//                .FirstOrDefaultAsync(p => p.Id == id);

//            if (package == null)
//                return NotFound();

//            var dto = new MembershipPackageDetailsDto
//            {
//                Id = package.Id,
//                Name = package.Name,
//                Description = package.Description,
//                Price = package.Price,
//                DurationMonths = package.DurationMonths,
//                BonusPoints = package.BonusPoints ?? 0,
//                // Đảm bảo ánh xạ IsActive cho Details DTO
//                IsActive = package.IsActive, // <-- THÊM THUỘC TÍNH NÀY VÀO DTO
//                Benefits = package.Benefits?.Select(b => new MembershipBenefitDto
//                {
//                    Id = b.Id,
//                    Description = b.Description,
//                    Type = b.Type,
//                    Value = b.Value ?? 0m
//                }).ToList()
//            };

//            return Ok(dto);
//        }
//        catch (Exception ex)
//        {
//            return StatusCode(500, $"Lỗi nội bộ server: {ex.Message}");
//        }
//    }


//    // POST: api/membershippackages
//    [HttpPost]
//    public async Task<IActionResult> Create(MembershipPackageCreateDto dto)
//    {
//        if (!ModelState.IsValid) // Nên thêm kiểm tra ModelState.IsValid
//        {
//            return BadRequest(ModelState);
//        }

//        var package = new MembershipPackage
//        {
//            Name = dto.Name,
//            Description = dto.Description,
//            Price = dto.Price,
//            DurationMonths = dto.DurationMonths,
//            BonusPoints = dto.BonusPoints,
//            IsActive = true, // Mặc định là Active khi tạo mới, hoặc lấy từ DTO nếu bạn muốn user nhập
//            Benefits = dto.Benefits?.Select(b => new MembershipBenefit
//            {
//                Description = b.Description,
//                Type = b.Type,
//                Value = b.Value
//            }).ToList()
//        };

//        _context.MembershipPackages.Add(package);
//        await _context.SaveChangesAsync();

//        return CreatedAtAction(nameof(GetById), new { id = package.Id }, null);
//    }

//    // PUT: api/membershippackages/5
//    [HttpPut("{id}")]
//    public async Task<IActionResult> Update(int id, MembershipPackageUpdateDto dto)
//    {
//        if (id != dto.Id)
//        {
//            return BadRequest("ID không khớp.");
//        }

//        if (!ModelState.IsValid) // Nên thêm kiểm tra ModelState.IsValid
//        {
//            return BadRequest(ModelState);
//        }

//        var package = await _context.MembershipPackages
//            .Include(p => p.Benefits)
//            .FirstOrDefaultAsync(p => p.Id == id);

//        if (package == null)
//            return NotFound();

//        package.Name = dto.Name;
//        package.Description = dto.Description;
//        package.Price = dto.Price;
//        package.DurationMonths = dto.DurationMonths;
//        package.BonusPoints = dto.BonusPoints;
//        package.IsActive = dto.IsActive; // <-- CẬP NHẬT TRẠNG THÁI TỪ DTO

//        if (package.Benefits != null)
//        {
//            _context.MembershipBenefits.RemoveRange(package.Benefits);
//        }

//        package.Benefits = dto.Benefits?.Select(b => new MembershipBenefit
//        {
//            Description = b.Description,
//            Type = b.Type,
//            Value = b.Value,
//            MembershipPackageId = package.Id
//        }).ToList() ?? new List<MembershipBenefit>();

//        _context.MembershipPackages.Update(package);
//        await _context.SaveChangesAsync();

//        return NoContent();
//    }

//    // DELETE: api/membershippackages/5
//    [HttpDelete("{id}")]
//    public async Task<IActionResult> Delete(int id)
//    {
//        var package = await _context.MembershipPackages
//            .Include(p => p.Benefits)
//            .FirstOrDefaultAsync(p => p.Id == id);

//        if (package == null)
//            return NotFound();

//        if (package.Benefits != null)
//        {
//            _context.MembershipBenefits.RemoveRange(package.Benefits);
//        }

//        _context.MembershipPackages.Remove(package);
//        await _context.SaveChangesAsync();

//        return NoContent();
//    }
//}