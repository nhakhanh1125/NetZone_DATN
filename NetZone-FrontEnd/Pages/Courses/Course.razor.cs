using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using System.Net.Http.Json;
using NETZONE_Shared.DTOs; // Đảm bảo bạn có DTO này

namespace NetZone_FrontEnd.Pages.Courses
{
    public partial class Course : ComponentBase
    {
        [Inject] HttpClient Http { get; set; } = default!;
        [Inject] IJSRuntime JS { get; set; } = default!;
        [Inject] IConfiguration Configuration { get; set; } = default!;
        private string? ApiBaseUrl => Configuration["ApiSettings:BaseUrl"];
        List<CourseDto>? courses;
        List<CourseCategoryDto> categories = new();
    
        CreateUpdateCourseDto newCourse = new();
        int editingId = 0;

        // --- Các biến trạng thái cho Modal Đánh giá ---
        private List<ReviewDto>? currentReviews;
        private CourseDto? selectedCourseForReviews;
        private bool isReviewModalVisible = false;
        private bool isLoadingReviews = false;
        private string? GetFullImageUrl(string? relativeOrAbsoluteUrl)
        {
            if (string.IsNullOrEmpty(relativeOrAbsoluteUrl))
            {
                return null; // Trả về null nếu không có URL
            }

            // Nếu URL đã là một URL đầy đủ, không cần làm gì cả.
            if (relativeOrAbsoluteUrl.StartsWith("http://") || relativeOrAbsoluteUrl.StartsWith("https://"))
            {
                return relativeOrAbsoluteUrl;
            }

            // Nếu là URL tương đối, ghép với Base URL
            return $"{ApiBaseUrl}{relativeOrAbsoluteUrl}";
        }
        protected override async Task OnInitializedAsync()
        {
            // Tải song song để tăng tốc độ
            await Task.WhenAll(LoadCategories(), LoadCourses());
            ResetNewCourseForm();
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
                newCourse.Id = editingId;
                res = await Http.PutAsJsonAsync($"api/courses/{editingId}", newCourse);
            }

            if (res.IsSuccessStatusCode)
            {
                await LoadCourses();
                ResetNewCourseForm();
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
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                Price = c.Price,
                DurationMonths = c.DurationMonths,
                CategoryId = c.CategoryId,
                Level = c.Level,
                IsActive = c.IsActive,
                ImageUrl = c.ImageUrl
            };
            editingId = c.Id;
        }

        void CancelEdit()
        {
            ResetNewCourseForm();
            editingId = 0;
        }
        private async Task DeleteCourse(int id)
        {
            if (!await JS.InvokeAsync<bool>("confirm", $"Bạn có chắc muốn xóa vĩnh viễn khóa học ID {id}?"))
                return;

            try
            {
                var res = await Http.DeleteAsync($"api/courses/{id}");
                if (res.IsSuccessStatusCode)
                {
                    await JS.InvokeVoidAsync("alert", "Xóa khóa học thành công!");
                    await LoadCourses();
                }
                else
                {
                    var error = await res.Content.ReadAsStringAsync();
                    await JS.InvokeVoidAsync("alert", $"Lỗi khi xóa: {error}");
                }
            }
            catch (Exception ex)
            {
                await JS.InvokeVoidAsync("alert", $"Đã xảy ra lỗi: {ex.Message}");
            }
        }
        async Task HandleImageUpload(InputFileChangeEventArgs e)
        {
            try
            {
                if (e.GetMultipleFiles().Count == 0) return;
                var file = e.GetMultipleFiles(1).First();
                var resized = await file.RequestImageFileAsync("image/jpeg", 800, 600);
                using var ms = new MemoryStream();
                await resized.OpenReadStream(maxAllowedSize: 5 * 1024 * 1024).CopyToAsync(ms);
                var content = new MultipartFormDataContent();
                var byteContent = new ByteArrayContent(ms.ToArray());
                byteContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
                content.Add(byteContent, "file", file.Name);
                var response = await Http.PostAsync("api/courses/upload-image", content);
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<UploadImageResult>();
                    newCourse.ImageUrl = result?.ImageUrl;
                }
                else
                {
                    var err = await response.Content.ReadAsStringAsync();
                    await JS.InvokeVoidAsync("alert", "Upload thất bại: " + err);
                }
            }
            catch (Exception ex)
            {
                await JS.InvokeVoidAsync("console.error", ex.ToString());
                await JS.InvokeVoidAsync("alert", "Lỗi khi xử lý ảnh: " + ex.Message);
            }
        }

        private void ResetNewCourseForm()
        {
            newCourse = new CreateUpdateCourseDto { Id = 0, IsActive = true, ImageUrl = null };
        }

        // --- Các phương thức xử lý Modal Đánh giá ---
        private async Task ShowReviews(CourseDto course)
        {
            selectedCourseForReviews = course;
            isReviewModalVisible = true;
            isLoadingReviews = true;
            currentReviews = null;
            StateHasChanged(); // Cập nhật UI để hiển thị modal và loading
            try
            {
                currentReviews = await Http.GetFromJsonAsync<List<ReviewDto>>($"api/reviews/course/{course.Id}");
            }
            catch (Exception ex)
            {
                await JS.InvokeVoidAsync("alert", $"Lỗi khi tải đánh giá: {ex.Message}");
            }
            finally
            {
                isLoadingReviews = false;
                StateHasChanged(); // Cập nhật UI để ẩn loading và hiển thị review
            }
        }

        private void CloseReviewModal()
        {
            isReviewModalVisible = false;
            currentReviews = null;
            selectedCourseForReviews = null;
        }

        // --- Lớp nội bộ ---
        private class UploadImageResult
        {
            public string ImageUrl { get; set; } = string.Empty;
        }
    }
}