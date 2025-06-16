using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using NetZone_FrontEnd.Models;
using System.Net.Http.Json;

namespace NetZone_FrontEnd.Pages.Courses
{
    public partial class CourseCategories : ComponentBase
    {
        [Inject]
        private HttpClient Http { get; set; } = default!;

        [Inject]
        private IJSRuntime JS { get; set; } = default!;

        private List<CourseCategoryDto2>? categories;
        private CreateUpdateDto newCategory = new();
        private int editingId = 0;

        protected override async Task OnInitializedAsync()
        {
            await LoadCategories();
        }

        private async Task LoadCategories()
        {
            categories = await Http.GetFromJsonAsync<List<CourseCategoryDto2>>("api/coursecategories");
        }

        private async Task SaveCategory()
        {
            if (string.IsNullOrWhiteSpace(newCategory.Name))
            {
                await JS.InvokeVoidAsync("alert", "Tên danh mục không được để trống");
                return;
            }

            HttpResponseMessage res;
            if (editingId == 0)
            {
                res = await Http.PostAsJsonAsync("api/coursecategories", new { newCategory.Name, newCategory.Description });
            }
            else
            {
                res = await Http.PutAsJsonAsync($"api/coursecategories/{editingId}", newCategory);
            }

            if (res.IsSuccessStatusCode)
            {
                await LoadCategories();
                newCategory = new();
                editingId = 0;
            }
            else
            {
                var error = await res.Content.ReadAsStringAsync();
                await JS.InvokeVoidAsync("alert", "Lỗi: " + error);
            }
        }

        private void EditCategory(CourseCategoryDto2 cat)
        {
            newCategory = new CreateUpdateDto
            {
                Id = cat.Id,
                Name = cat.Name,
                Description = cat.Description
            };
            editingId = cat.Id;
        }

        private void CancelEdit()
        {
            newCategory = new();
            editingId = 0;
        }

        private async Task DeleteCategory(int id)
        {
            if (!await JS.InvokeAsync<bool>("confirm", $"Bạn có chắc muốn xóa danh mục ID {id}?"))
                return;

            var res = await Http.DeleteAsync($"api/coursecategories/{id}");
            if (res.IsSuccessStatusCode)
            {
                await LoadCategories();
            }
            else
            {
                var error = await res.Content.ReadAsStringAsync();
                await JS.InvokeVoidAsync("alert", "Lỗi: " + error);
            }
        }
    }
}