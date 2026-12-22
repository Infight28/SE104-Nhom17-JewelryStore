using Microsoft.EntityFrameworkCore;
using JewelryStore.Web.Data;
using JewelryStore.Web.Services;
using JewelryStore.Web.Services.Auth;
using Microsoft.AspNetCore.Mvc;
var builder = WebApplication.CreateBuilder(args);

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
