using Microsoft.EntityFrameworkCore;
using JewelryStore.Web.Data;
var builder = WebApplication.CreateBuilder(args);

// GIAI ĐOẠN 0: MVC shell. Đăng ký DbContext, Identity, Services sau khi ERD được duyệt.
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    var connectionString = builder.Configuration
        .GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException(
            "DefaultConnection is not configured.");

    options.UseSqlServer(connectionString);
});
var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Production: bật HTTPS tại hosting/reverse-proxy; demo local chạy HTTP không bị lỗi cert.
app.UseStaticFiles();
app.UseRouting();

// CHƯA CÓ server-side auth: KHÔNG thêm UseAuthorization() và tuyên bố an toàn lúc này.
// Sau khi cấu hình Identity/Cookies, dùng app.UseAuthentication(); app.UseAuthorization();

app.MapGet("/healthz", () => Results.Ok(new
{
    status = "ok",
    stage = "mvc-starter",
    warning = "No database or server-side authentication"
}));

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
