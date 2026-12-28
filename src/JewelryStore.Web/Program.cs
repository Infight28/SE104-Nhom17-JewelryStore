using Microsoft.EntityFrameworkCore;
using JewelryStore.Web.Data;
using JewelryStore.Web.Services;
using JewelryStore.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
var bootstrapManager = args.Contains("--bootstrap-manager", StringComparer.Ordinal);
var builder = WebApplication.CreateBuilder(args.Where(x => x != "--bootstrap-manager").ToArray());

// Các module nghiệp vụ dùng chung ApplicationDbContext và migrations của nhóm.
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    var connectionString = builder.Configuration
        .GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException(
            "DefaultConnection is not configured.");

    options.UseSqlServer(connectionString);
});
builder.Services.AddSalesInventoryBackend();
builder.Services.AddServiceModuleBackend();
builder.Services.AddStoreAuthentication(builder.Environment.IsDevelopment());
var app = builder.Build();

if (bootstrapManager)
{
    try
    {
        if (builder.Configuration.GetValue<bool>("SetupAuthAccounts"))
            throw new InvalidOperationException("Không kết hợp hai chế độ tạo tài khoản.");
        var created = await InitialManagerSetup.RunAsync(app.Services,
            Environment.GetEnvironmentVariable("JEWELRY_BOOTSTRAP_MANAGER_ID"),
            Environment.GetEnvironmentVariable("JEWELRY_BOOTSTRAP_MANAGER_NAME"),
            Environment.GetEnvironmentVariable("JEWELRY_BOOTSTRAP_MANAGER_USERNAME"),
            Environment.GetEnvironmentVariable("JEWELRY_BOOTSTRAP_MANAGER_PASSWORD"));
        Console.WriteLine(created ? "Đã tạo quản lý đầu tiên." : "Đã có quản lý đang hoạt động; không thay đổi dữ liệu.");
    }
    catch (Exception exception)
    {
        Console.Error.WriteLine(exception is InvalidOperationException
            ? $"Không thể khởi tạo quản lý: {exception.Message}"
            : "Không thể khởi tạo quản lý. Kiểm tra kết nối, schema và xung đột dữ liệu; không thử ghi đè tài khoản.");
        Environment.ExitCode = 1;
    }
    return;
}

if (builder.Configuration.GetValue<bool>("SetupAuthAccounts"))
{
    try
    {
        await DevelopmentAccountSetup.RunAsync(app.Services, app.Environment);
    }
    catch (Exception exception)
    {
        Console.Error.WriteLine($"Không thể tạo tài khoản thử: {exception.Message}");
        Environment.ExitCode = 1;
    }
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

// Production: bật HTTPS tại hosting/reverse-proxy; demo local chạy HTTP không bị lỗi cert.
app.UseStaticFiles();
// Lỗi không có nội dung (404, 400...) trên trang web hiện trang thông báo thay vì trang trắng. API giữ nguyên phản hồi.
app.UseWhen(context => !AccountCookieEvents.IsApiRequest(context.Request),
    pages => pages.UseStatusCodePagesWithReExecute("/Home/StatusPage"));
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapGet("/healthz", () => Results.Ok(new
{
    status = "ok",
    stage = "authentication-integration"
})).AllowAnonymous();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

public partial class Program { }
