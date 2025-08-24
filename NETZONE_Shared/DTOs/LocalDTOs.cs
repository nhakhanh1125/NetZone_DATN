using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs
{
    // In NETZONE_Shared/DTOs/LocalDetailsDto.cs

    // DTO cho một ảnh cụ thể
    public class LocalImageDto
    {
        public int Id { get; set; }
        public string ImageUrl { get; set; }
        public string? Caption { get; set; }
    }

    // DTO cho chi tiết một khu vực, bao gồm danh sách ảnh
    public class LocalDetailsDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string? Description { get; set; }
        public List<LocalImageDto> Images { get; set; } = new List<LocalImageDto>();
    }

    public class LocalCreateUpdateDto
    {
        // Chỉ chứa các trường cần thiết từ form
        public string Name { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; }
    }
    public class LocalUpdateDto
    {
        [Required]
        public int Id { get; set; }

        [Required]
        public string OldName { get; set; }

        [Required(ErrorMessage = "Tên khu vực không được để trống")]
        [StringLength(100)]
        public string NewName { get; set; }
        public bool IsActive { get; set; }
        public string? Description { get; set; }
    }
    public class CourtCreateUpdateDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Location { get; set; }
        public decimal Price { get; set; }
        public bool IsActive { get; set; }

    }

    public class LocalDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string? Description { get; set; }
        // Sử dụng danh sách LocalImageDto, không phải LocalImage
        public bool IsActive { get; set; }= true;
        public ICollection<LocalImageDto>? Images { get; set; }
    }

}