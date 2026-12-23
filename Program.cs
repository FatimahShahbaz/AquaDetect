
using AquaDetect.Middleware;
using AquaDetect.Data;
using AquaDetect.Hubs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using AquaDetect.Interfaces;
using AquaDetect.Repositories;
using Microsoft.Extensions.FileProviders;

namespace AquaDetect
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Database
            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));

            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            // Identity with Roles
            builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
                options.SignIn.RequireConfirmedAccount = true)
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();

            // MVC
            builder.Services.AddControllersWithViews();

            // Repositories
            builder.Services.AddScoped<IReportRepository, ReportRepository>();
            builder.Services.AddScoped<IUserRepository, UserRepository>();
            builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
            builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

            // Sessions
            builder.Services.AddDistributedMemoryCache();

            builder.Services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(1);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
            });

            builder.Services.AddSignalR();
            builder.Services.AddMemoryCache();

            var app = builder.Build();

            // Custom Request Logging Middleware
            app.UseMiddleware<RequestLoggingMiddleware>();

            // Create default roles
            using (var scope = app.Services.CreateScope())
            {
                var roleManager = scope.ServiceProvider
                    .GetRequiredService<RoleManager<IdentityRole>>();

                string[] roles = { "Admin", "Reporter" };

                foreach (var role in roles)
                {
                    if (!await roleManager.RoleExistsAsync(role))
                    {
                        await roleManager.CreateAsync(new IdentityRole(role));
                    }
                }
            }

            // Configure HTTP request pipeline
            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();

            // Persistent upload directory
            var uploadsRoot = app.Environment.IsDevelopment()
                ? Path.Combine(app.Environment.WebRootPath!, "uploads")
                : Path.Combine(
                    Environment.GetEnvironmentVariable("HOME")
                        ?? app.Environment.ContentRootPath,
                    "data",
                    "uploads");

            Directory.CreateDirectory(uploadsRoot);

            // Legacy uploads directory
            var legacyUploadsRoot = Path.Combine(
                app.Environment.WebRootPath!,
                "uploads");

            var uploadProviders = new List<IFileProvider>
            {
                new PhysicalFileProvider(uploadsRoot)
            };

            // Allow access to existing photos if they still exist
            if (!string.Equals(
                Path.GetFullPath(uploadsRoot),
                Path.GetFullPath(legacyUploadsRoot),
                StringComparison.OrdinalIgnoreCase))
            {
                Directory.CreateDirectory(legacyUploadsRoot);

                uploadProviders.Add(
                    new PhysicalFileProvider(legacyUploadsRoot));
            }

            // Serve uploaded photos
            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new CompositeFileProvider(uploadProviders),
                RequestPath = "/uploads"
            });

            app.UseRouting();

            // Sessions
            app.UseSession();

            // Authentication and Authorization
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.MapHub<NotificationHub>("/notificationHub");

            app.MapRazorPages()
               .WithStaticAssets();

            app.Run();
        }
    }
}
