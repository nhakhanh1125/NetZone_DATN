
using NETZONE_BackEnd.Data;
using NETZONE_BackEnd.DTO;
using NETZONE_BackEnd.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[Route("api/[controller]")]
[ApiController]
public class MembershipPackageController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public MembershipPackageController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: api/MembershipPackage
    [HttpGet]
    public async Task<ActionResult<IEnumerable<MembershipPackageListDto>>> GetAll()
    {
        var packages = await _context.MembershipPackages
            .AsNoTracking()
            .Select(p => new MembershipPackageListDto
            {
                Id = p.Id,
                Name = p.Name,
                Price = p.Price,
                DurationMonths = p.DurationMonths,
                BonusPoints = p.BonusPoints ?? 0
            })
            .ToListAsync();

        return Ok(packages);
    }

    // GET: api/MembershipPackage/5
    [HttpGet("{id}")]
    public async Task<ActionResult<MembershipPackageDetailDto>> GetById(int id)
    {
        var package = await _context.MembershipPackages
            .Include(p => p.Benefits)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (package == null)
            return NotFound();

        var dto = new MembershipPackageDetailDto
        {
            Id = package.Id,
            Name = package.Name,
            Description = package.Description,
            Price = package.Price,
            DurationMonths = package.DurationMonths,
            BonusPoints = package.BonusPoints ?? 0,
            Benefits = package.Benefits.Select(b => new MembershipBenefitDto
            {
                Id = b.Id,
                Description = b.Description,
                Type = b.Type,
                Value = b.Value ?? 0m
            }).ToList()
        };

        return Ok(dto);
    }

    // POST: api/MembershipPackage
    [HttpPost]
    public async Task<IActionResult> Create(MembershipPackageCreateDto dto)
    {
        var package = new MembershipPackage
        {
            Name = dto.Name,
            Description = dto.Description,
            Price = dto.Price,
            DurationMonths = dto.DurationMonths,
            BonusPoints = dto.BonusPoints,
            Benefits = dto.Benefits?.Select(b => new MembershipBenefit
            {
                Description = b.Description,
                Type = b.Type,
                Value = b.Value
            }).ToList()
        };

        _context.MembershipPackages.Add(package);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = package.Id }, null);
    }

    // PUT: api/MembershipPackage/5
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, MembershipPackageUpdateDto dto)
    {
        var package = await _context.MembershipPackages
            .Include(p => p.Benefits)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (package == null)
            return NotFound();

        package.Name = dto.Name;
        package.Description = dto.Description;
        package.Price = dto.Price;
        package.DurationMonths = dto.DurationMonths;
        package.BonusPoints = dto.BonusPoints;

        // Cập nhật danh sách Benefits (xóa cũ - thêm mới)
        _context.MembershipBenefits.RemoveRange(package.Benefits);
        package.Benefits = dto.Benefits?.Select(b => new MembershipBenefit
        {
            Description = b.Description,
            Type = b.Type,
            Value = b.Value
        }).ToList();

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/MembershipPackage/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var package = await _context.MembershipPackages
            .Include(p => p.Benefits)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (package == null)
            return NotFound();

        _context.MembershipBenefits.RemoveRange(package.Benefits);
        _context.MembershipPackages.Remove(package);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
