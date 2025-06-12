using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using System.Net.Http.Json;

namespace NetZone_FrontEnd // Đảm bảo đúng namespace của bạn
{
    public partial class UserProfileComponent : ComponentBase
    {
        [Inject] private HttpClient Http { get; set; } = default!;
        [Inject] private NavigationManager Navigation { get; set; } = default!;
        [Inject] private ILocalStorageService LocalStorage { get; set; } = default!;

        protected UserProfileDto? profile;
        protected string? uploadError;
        protected string? previewImage;

        protected override async Task OnInitializedAsync()
        {
            try
            {
                profile = await Http.GetFromJsonAsync<UserProfileDto>("api/auth/profile");
            }
            catch
            {
                Navigation.NavigateTo("/login");
            }
        }

        protected string GetAvatarUrl()
        {
            if (!string.IsNullOrWhiteSpace(profile?.AvatarUrl))
            {
                var baseUrl = Http.BaseAddress?.ToString().TrimEnd('/');
                return string.IsNullOrEmpty(baseUrl)
                    ? profile.AvatarUrl!
                    : $"{baseUrl}{profile.AvatarUrl}";
            }
            return "/images/Zani.jpg";
        }

        protected async Task OnInputFileChange(InputFileChangeEventArgs e)
        {
            uploadError = null;
            var file = e.File;
            if (file == null)
            {
                uploadError = "Không có file chọn.";
                return;
            }

            using var memStream = new MemoryStream();
            await file.OpenReadStream(10 * 1024 * 1024).CopyToAsync(memStream);
            var bytes = memStream.ToArray();
            previewImage = $"data:{file.ContentType};base64,{Convert.ToBase64String(bytes)}";
            StateHasChanged();

            var content = new MultipartFormDataContent();
            content.Add(new ByteArrayContent(bytes), "avatar", file.Name);

            var res = await Http.PostAsync("api/auth/upload-avatar", content);
            if (res.IsSuccessStatusCode)
            {
                var newUrl = await res.Content.ReadAsStringAsync();
                if (profile != null)
                {
                    profile.AvatarUrl = newUrl.Replace("\\", "/");
                    previewImage = null;
                    StateHasChanged();
                }
            }
            else
            {
                uploadError = "Upload avatar thất bại.";
            }
        }

        protected async Task HandleValidSubmit()
        {
            if (profile == null) return;
            var response = await Http.PutAsJsonAsync("api/auth/UpdateProfile", profile);
            if (!response.IsSuccessStatusCode)
            {
                uploadError = await response.Content.ReadAsStringAsync();
            }
        }

        public class UserProfileDto
        {
            public Guid Id { get; set; }
            public string FullName { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string? PhoneNumber { get; set; }
            public string? Gender { get; set; }
            public DateTime? DateOfBirth { get; set; }
            public string? AvatarUrl { get; set; }
            public string? RoleName { get; set; }
        }
    }
}
