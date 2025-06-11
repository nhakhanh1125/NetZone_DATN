using System.ComponentModel.DataAnnotations;

namespace NETZONE_BackEnd.DTO
{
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
}
