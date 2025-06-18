using System.ComponentModel.DataAnnotations;

namespace NETZONE_Shared.DTOs
{
    public class MembershipPackageUpdateDto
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
