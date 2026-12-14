using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Day6_Nông_Văn_NguyênContext") ?? throw new InvalidOperationException("Connection string 'Day6_Nông_Văn_NguyênContext' not found.");

builder.Services.AddDbContext<Day6_Nông_Văn_NguyênContext>(options => options.UseSqlServer(connectionString));

// Cấu hình Identity để quản lý tài khoản và phân quyền
builder.Services.AddIdentity<IdentityUser, IdentityRole>()
    .AddEntityFrameworkStores<Day6_Nông_Văn_NguyênContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(cookie =>
{
    cookie.LoginPath = "/Account/Login";
    cookie.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddHttpClient("Gemini", client =>
{
    client.BaseAddress = new Uri("https://generativelanguage.googleapis.com/v1beta/models/");
    client.Timeout = TimeSpan.FromSeconds(40);
}).RedactLoggedHeaders(new[] { "x-goog-api-key" });

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("Chat", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.Identity?.Name ?? "guest",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// Xác thực người dùng trước khi kiểm tra quyền truy cập
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Tạo các vai trò nếu chưa có trong cơ sở dữ liệu
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var name in new[] { "Admin", "User" })
    {
        if (!await roleManager.RoleExistsAsync(name))
        {
            EnsureSuccess(await roleManager.CreateAsync(new IdentityRole(name)));
        }
    }

    // Chỉ tạo Admin khi đã cấu hình mật khẩu trong môi trường Development.
    if (app.Environment.IsDevelopment())
    {
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        const string email = "nongvannguyen20202023@gmail.com";
        if (builder.Configuration["Admin:Password"] is { Length: > 0 } password
            && await userManager.FindByNameAsync(email) == null)
        {
            var admin = new IdentityUser(email) { Email = email };
            EnsureSuccess(await userManager.CreateAsync(admin, password));
            EnsureSuccess(await userManager.AddToRoleAsync(admin, "Admin"));
        }
    }
}

await app.RunAsync();

static void EnsureSuccess(IdentityResult result)
{
    if (!result.Succeeded)
    {
        throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));
    }
}
