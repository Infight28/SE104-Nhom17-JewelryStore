using JewelryStore.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddSalesInventoryBackend(builder.Configuration);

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
