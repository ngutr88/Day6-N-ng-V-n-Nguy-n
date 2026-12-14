using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
namespace Day6_Nông_Văn_Nguyên
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            var connectionString = builder.Configuration.GetConnectionString("Day6_Nông_Văn_NguyênContext") ?? throw new InvalidOperationException("Connection string 'Day6_Nông_Văn_NguyênContext' not found.");

            builder.Services.AddDbContext<Day6_Nông_Văn_NguyênContext>(options => options.UseSqlServer(connectionString));

            builder.Services.AddIdentity<IdentityUser, IdentityRole>()
                .AddEntityFrameworkStores<Day6_Nông_Văn_NguyênContext>()
                .AddDefaultTokenProviders();
            builder.Services.ConfigureApplicationCookie(cookie =>
            {
                cookie.LoginPath = "/Account/Login";
                cookie.AccessDeniedPath = "/Account/AccessDenied";
            });
            builder.Services.AddControllersWithViews();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            using (var scope = app.Services.CreateScope())
            {
                var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
                foreach (var name in new[] { "Admin", "User" })
                    if (!await roles.RoleExistsAsync(name))
                        EnsureSuccess(await roles.CreateAsync(new IdentityRole(name)));

                if (app.Environment.IsDevelopment())
                {
                    var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
                    const string email = "nongvannguyen20202023@gmail.com";
                    if (builder.Configuration["Admin:Password"] is { Length: > 0 } password
                        && await users.FindByNameAsync(email) == null)
                    {
                        var admin = new IdentityUser(email) { Email = email };
                        EnsureSuccess(await users.CreateAsync(admin, password));
                        EnsureSuccess(await users.AddToRoleAsync(admin, "Admin"));
                    }
                }
            }
            await app.RunAsync();
        }

        private static void EnsureSuccess(IdentityResult result)
        {
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));
        }
    }
}
