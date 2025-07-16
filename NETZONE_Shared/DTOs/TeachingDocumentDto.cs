using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NETZONE_Shared.DTOs
{
    public class TeachingDocumentDto
    {
        public int Id { get; set; }
        public string FileName { get; set; }
        public string? Description { get; set; }
        public string FileUrl { get; set; } // Đường dẫn đầy đủ để tải về
        public string FileType { get; set; }
        public long FileSize { get; set; } // Hiển thị cho người dùng
        public DateTime UploadedAt { get; set; }
        public string UploaderName { get; set; }
        public string ClassName { get; set; } // Tên của Coach đã upload
    }
}
