using System.ComponentModel.DataAnnotations; // Đảm bảo đã include namespace này

namespace NETZONE_Shared.DTO
{
   
    public class MembershipBenefitCreateDto
    {
        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string Type { get; set; } = string.Empty;

        [Range(0, double.MaxValue)]
        public decimal? Value { get; set; }

        [Required]
        public int MembershipPackageId { get; set; }
    }
    public class MembershipBenefitDto
    {
        public int Id { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public decimal? Value { get; set; }
    }
    public class MembershipBenefitUpdateDto : MembershipBenefitCreateDto
    {
        [Required]
        public int Id { get; set; }

        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string Type { get; set; } = string.Empty;

        [Range(0, double.MaxValue)]
        public decimal? Value { get; set; }

        [Required]
        public int MembershipPackageId { get; set; }
    }
    public class MembershipPackageCreateDto
    {
        [Required]
        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        [Range(1, 36)]
        public int DurationMonths { get; set; }

        [Range(0, int.MaxValue)]
        public int? BonusPoints { get; set; }
        public bool IsActive { get; set; }


        public List<MembershipBenefitCreateDto>? Benefits { get; set; }
    }
    public class MembershipPackageDetailsDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int DurationMonths { get; set; }
        public int? BonusPoints { get; set; }
        public bool IsActive { get; set; }


        public List<MembershipBenefitDto> Benefits { get; set; } = new();
    }

    public class MembershipPackageDto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên gói là bắt buộc")]
        [StringLength(100, ErrorMessage = "Tên quá dài")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [Range(0, 1000000, ErrorMessage = "Giá phải từ 0 trở lên")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Thời hạn là bắt buộc")]
        [Range(1, 36, ErrorMessage = "Thời hạn tối thiểu 1 tháng, tối đa 36 tháng")]
        public int DurationInMonths { get; set; }
    }
    public class MembershipPackageListDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int DurationMonths { get; set; }
        public int? BonusPoints { get; set; }
        public bool IsActive { get; set; }

    }
    public class MembershipPackageUpdateDto : MembershipPackageCreateDto
    {
    
        [Required]
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        [Range(1, 36)]
        public int DurationMonths { get; set; }

        [Range(0, int.MaxValue)]
        public int BonusPoints { get; set; }
        public bool IsActive { get; set; }


        public List<MembershipBenefitUpdateDto>? Benefits { get; set; }
    }

}
