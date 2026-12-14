using JewelryStore.Web.FrontendPreview;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// FrontendPreview layer: xác thực Cookie & kho dữ liệu mô phỏng phía Server (không dùng localStorage)
// để toàn bộ Razor Views và phân quyền 3 vai trò chạy thực tế trên localhost.
// Khi nhóm hoàn thiện SQL Server + EF Core + Identity (Trâm, Cường, Đức Bảo, Viễn),
// chỉ cần thay đăng ký IPreviewJewelryStore bằng các Service thật theo docs/frontend/VIEWMODEL_CONTRACT.md.
builder.Services.AddSingleton<IPreviewJewelryStore, InMemoryPreviewStore>();

builder.Services
    .AddAuthentication(PreviewAuthConstants.AuthScheme)
    .AddCookie(PreviewAuthConstants.AuthScheme, options =>
    {
        options.Cookie.Name = "SevenTeenJewellers.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

builder.Services.AddAuthorization();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/healthz", () => Results.Ok(new
{
    status = "ok",
    stage = "mvc-razor-frontend",
    branch = "feature/frontend-giabao",
    storage = "InMemoryPreviewStore (ready to swap for EF Core SQL Server)"
}));

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
