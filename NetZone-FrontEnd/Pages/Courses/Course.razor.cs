using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using NetZone_FrontEnd.Models;
using System.Net.Http.Json;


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
                res = await Http.PutAsJsonAsync($"api/courses/{editingId}", newCourse);
            }

            if (res.IsSuccessStatusCode)
            {
                await LoadCourses();
                newCourse = new();
                editingId = 0;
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
                Name = c.Name,
                Description = c.Description,
                Price = c.Price,
                DurationMonths = c.DurationMonths,
                CategoryId = c.CategoryId,
                Level = c.Level,
                IsActive = c.IsActive
            };
            editingId = c.Id;
        }

        void CancelEdit()
        {
            newCourse = new();
            editingId = 0;
        }

        async Task DeleteCourse(int id)
        {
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
    }
}