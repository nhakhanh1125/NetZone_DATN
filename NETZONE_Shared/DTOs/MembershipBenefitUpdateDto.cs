using System.ComponentModel.DataAnnotations;

namespace NETZONE_Shared.DTOs
{
    public class MembershipBenefitUpdateDto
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

}
