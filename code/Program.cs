using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using MyDotnetProject.Data;
using MyDotnetProject.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
    );

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Auth";
        options.AccessDeniedPath = "/Auth/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;

        // Mỗi request kiểm tra lại DB để khóa tài khoản / đổi quyền có hiệu lực ngay,
        // không phải chờ cookie hết hạn.
        options.Events = new CookieAuthenticationEvents
        {
            OnValidatePrincipal = async context =>
            {
                var principal = context.Principal;
                var idValue = principal?.FindFirstValue(ClaimTypes.NameIdentifier);

                if (principal == null || !int.TryParse(idValue, out var userId))
                {
                    await RejectAsync(context);
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);

                if (user == null || !user.is_active)
                {
                    await RejectAsync(context);
                    return;
                }

                // Thông tin trong cookie đã cũ -> cấp lại claims theo dữ liệu mới nhất
                if (principal.FindFirstValue(ClaimTypes.Role) != user.role
                    || principal.FindFirstValue(ClaimTypes.Name) != user.name
                    || principal.FindFirstValue(ClaimTypes.Email) != user.email)
                {
                    var identity = new ClaimsIdentity(new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                        new Claim(ClaimTypes.Name, user.name),
                        new Claim(ClaimTypes.Email, user.email),
                        new Claim(ClaimTypes.Role, user.role),
                    }, CookieAuthenticationDefaults.AuthenticationScheme);

                    context.ReplacePrincipal(new ClaimsPrincipal(identity));
                    context.ShouldRenew = true;
                }
            }
        };
    });

// Mặc định mọi trang đều yêu cầu đăng nhập; chỉ trang có [AllowAnonymous] (đăng nhập / đăng ký) mới truy cập tự do
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.AddScoped<IImageStorage, ImageStorage>();

var app = builder.Build();

// dotnet run -- seed-admin [email] [password] [name]
if (args.FirstOrDefault() == "seed-admin")
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    context.Database.Migrate();
    return AdminSeeder.Run(context, args.Skip(1).ToArray());
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
// MapStaticAssets chỉ phục vụ file có sẵn lúc build, nên ảnh upload lúc chạy cần UseStaticFiles
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// CSS/JS phải tải được ở cả trang đăng nhập
app.MapStaticAssets().AllowAnonymous();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=HomeAdmin}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
return 0;

static async Task RejectAsync(CookieValidatePrincipalContext context)
{
    context.RejectPrincipal();
    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
}
