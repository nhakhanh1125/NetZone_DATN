using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NETZONE_BackEnd.Data;
using NETZONE_BackEnd.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.IdentityModel.Tokens.Jwt;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;
using NETZONE_BackEnd.Models;
using NETZONE_BackEnd;
using System;

var builder = WebApplication.CreateBuilder(args);

// CORS: Cho phép Blazor (https://localhost:7199) gọi đến API
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowBlazorClient", policy =>
    {
        policy.WithOrigins("https://localhost:7199")
        .AllowAnyHeader()
        .AllowAnyMethod();
    });
});

// Controller + JSON config
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.WriteIndented = true;
    });

// Swagger (tùy chọn)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Repository custom


// Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
})
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// ✅ AUTH: Dùng JWT là mặc định (không phải Cookie)
//builder.Services.AddAuthentication(options =>
//{
//    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
//    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
//})
//.AddJwtBearer(options =>
//{
//    options.TokenValidationParameters = new TokenValidationParameters
//    {
//        ValidateIssuer = true,
//        ValidateAudience = true,
//        ValidateLifetime = true,
//        ValidateIssuerSigningKey = true,
//        ValidIssuer = builder.Configuration["Jwt:Issuer"],
//        ValidAudience = builder.Configuration["Jwt:Audience"],
//        IssuerSigningKey = new SymmetricSecurityKey(
//    Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"])),
//        NameClaimType = JwtRegisteredClaimNames.Sub,
//        RoleClaimType = ClaimTypes.Role,
//        ClockSkew = TimeSpan.Zero
//    };
//})
//;


var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        Console.WriteLine("try");
        var context = services.GetRequiredService<ApplicationDbContext>();
        // Get the RoleManager service from the DI container, now requesting IdentityRole<Guid>
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>(); // CHANGED HERE

        // Call your updated SeedData.Initialize method asynchronously
        // This will create users (if not exists) and seed the roles
        await SeedData.Initialize(context, roleManager); // Changed from InitializeAsync to Initialize
        Console.WriteLine("Database seeding completed successfully.");
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while seeding the database with roles and users.");
    }
}

// Middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseCors(builder =>
{
    builder.AllowAnyOrigin()
           .AllowAnyMethod()
           .AllowAnyHeader();
});
app.UseStaticFiles();
app.UseHttpsRedirection();

app.UseCors("AllowBlazorClient");



app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
