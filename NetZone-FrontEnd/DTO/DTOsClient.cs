using System.ComponentModel.DataAnnotations; // Đảm bảo đã include namespace này

namespace NETZONE_FrontEnd.DTO
{
    /// <summary>
    /// DTO để tạo một MembershipBenefit mới.
    /// Bao gồm ID của MembershipPackage mà nó thuộc về.
    /// </summary>
    public class MembershipPackageDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int DurationMonths { get; set; }
        public int? BonusPoints { get; set; }

        public List<MembershipBenefitDto> Benefits { get; set; } = new();
    }

    public class MembershipBenefitDto
    {
        public int Id { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public decimal? Value { get; set; }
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
    public class MembershipPackageCreateDto
    {
        [Required]
        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        public int DurationMonths { get; set; }

        public int? BonusPoints { get; set; }
        public bool IsActive { get; set; }


        public List<MembershipBenefitCreateDto> Benefits { get; set; } = new();
    }

    public class MembershipBenefitCreateDto
    {
        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string Type { get; set; } = string.Empty;

        public decimal? Value { get; set; }
    }
    public class MembershipPackageUpdateDto : MembershipPackageCreateDto
    {
        public int Id { get; set; }

        public new List<MembershipBenefitUpdateDto> Benefits { get; set; } = new();
    }

    public class MembershipBenefitUpdateDto : MembershipBenefitCreateDto
    {
        public int Id { get; set; }
    }

    public class MembershipPackageDetailsDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int DurationMonths { get; set; }
        public bool IsActive { get; set; }
        public int? BonusPoints { get; set; }
        public List<MembershipBenefitDto> Benefits { get; set; } = new();
    }
}
