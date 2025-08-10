using Blazored.LocalStorage;

using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.AspNetCore.Components.Authorization;
using NetZone_FrontEnd;
using NetZone_FrontEnd.Services;



var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.Services.AddScoped<ICourtService, CourtService>();
builder.Services.AddScoped<ICourseService, CourseService>();

builder.Services.AddScoped<IMembershipService, MembershipService>();
builder.Services.AddScoped<AuthHeaderHandler>();

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IScheduleService, ScheduleService>();
builder.Services.AddScoped<ICoachService, CoachService>();
builder.Services.AddScoped<IRegistrationService, RegistrationService>();
builder.Services.AddScoped<IUserManagementService, UserManagementService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<ITeachingDocumentService, TeachingDocumentService>();
builder.Services.AddScoped<IFeedbackService, FeedbackService>();
// Cấu hình HttpClient để sử dụng handler này
builder.Services.AddScoped(sp =>
{
    // Lấy AuthHeaderHandler đã được đăng ký
    var authHeaderHandler = sp.GetRequiredService<AuthHeaderHandler>();

    // Gán handler cho HttpClient
    authHeaderHandler.InnerHandler = new HttpClientHandler();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICourseService, CourseService>();

    return new HttpClient(authHeaderHandler)
    {
        BaseAddress = new Uri("https://localhost:7168")
    };
});
builder.Services.AddBlazoredLocalStorage();

builder.Services.AddScoped<CustomAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(provider =>
    provider.GetRequiredService<CustomAuthStateProvider>());
builder.Services.AddScoped<ScheduleService>();
builder.Services.AddAuthorizationCore();

await builder.Build().RunAsync();
