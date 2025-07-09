// Course.razor.cs
using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using System.Net.Http.Json;
using NETZONE_Shared.DTOs; // Đảm bảo DTOs đã được định nghĩa và có IsActive

namespace NetZone_FrontEnd.Pages.Courses
{
    public partial class Course : ComponentBase
    {
        [Inject] HttpClient Http { get; set; } = default!;
        [Inject] IJSRuntime JS { get; set; } = default!;

        List<CourseDto>? courses;
        List<CourseCategoryDto> categories = new();

        CreateUpdateCourseDto newCourse = new();
        int editingId = 0;

        protected override async Task OnInitializedAsync()
        {
            await LoadCategories();
            await LoadCourses();
            ResetNewCourseForm(); // Khởi tạo ban đầu với IsActive = true
        }

        async Task LoadCategories()
        {
            categories = await Http.GetFromJsonAsync<List<CourseCategoryDto>>("api/coursecategories") ?? new();
        }

        async Task LoadCourses()
        {
            courses = await Http.GetFromJsonAsync<List<CourseDto>>("api/courses");
        }

        async Task SaveCourse()
        {
            if (string.IsNullOrWhiteSpace(newCourse.Name) || newCourse.CategoryId == 0)
            {
                await JS.InvokeVoidAsync("alert", "Vui lòng điền tên và chọn danh mục.");
                return;
            }

            HttpResponseMessage res;
            if (editingId == 0)
            {
                res = await Http.PostAsJsonAsync("api/courses", newCourse);
            }
            else
            {
                // Khi chỉnh sửa, đảm bảo Id của newCourse khớp với editingId
                // Điều này quan trọng vì backend PUT api/courses/{id} so sánh id trong URL với id trong body
                newCourse.Id = editingId;
                res = await Http.PutAsJsonAsync($"api/courses/{editingId}", newCourse);
            }

            if (res.IsSuccessStatusCode)
            {
                await LoadCourses(); // Tải lại danh sách khóa học để hiển thị cái mới
                ResetNewCourseForm(); // Reset form sau khi thêm/cập nhật thành công
            }
            else
            {
                var error = await res.Content.ReadAsStringAsync();
                await JS.InvokeVoidAsync("alert", "Lỗi: " + error);
            }
        }

        void EditCourse(CourseDto c)
        {
            newCourse = new CreateUpdateCourseDto
            {
                Id = c.Id, // <-- Đảm bảo Id được gán khi chỉnh sửa
                Name = c.Name,
                Description = c.Description,
                Price = c.Price,
                DurationMonths = c.DurationMonths,
                CategoryId = c.CategoryId,
                Level = c.Level,
                IsActive = c.IsActive // Đảm bảo lấy đúng trạng thái từ đối tượng sửa
            };
            editingId = c.Id;
        }

        void CancelEdit()
        {
            ResetNewCourseForm(); // Reset form về trạng thái thêm mới
            editingId = 0;
        }

        async Task DeleteCourse(int id)
        {
            // Thay thế alert bằng modal tùy chỉnh nếu có thể, như hướng dẫn.
            // Hiện tại vẫn dùng confirm như trong mã của bạn
            if (!await JS.InvokeAsync<bool>("confirm", $"Bạn có chắc muốn xóa khóa học ID {id}?"))
                return;

            var res = await Http.DeleteAsync($"api/courses/{id}");
            if (res.IsSuccessStatusCode)
            {
                await LoadCourses();
            }
            else
            {
                var error = await res.Content.ReadAsStringAsync();
                await JS.InvokeVoidAsync("alert", "Lỗi: " + error);
            }
        }

        // Hàm hỗ trợ để reset form và đặt IsActive = true và Id = 0
        private void ResetNewCourseForm()
        {
            newCourse = new CreateUpdateCourseDto
            {
                Id = 0, // <-- Reset Id về 0 khi thêm mới
                IsActive = true // Mặc định là Hoạt động khi tạo mới
            };
        }
    }
}