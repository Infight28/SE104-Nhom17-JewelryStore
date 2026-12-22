using System.Data;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Auth;

public static class DevelopmentAccountSetup
{
    public static async Task RunAsync(IServiceProvider services, IHostEnvironment environment,
        CancellationToken ct = default)
    {
        if (!environment.IsDevelopment())
            throw new InvalidOperationException("Chỉ tạo tài khoản thử trong môi trường Development.");

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<NguoiDung>>();
        // The schema must already exist. This command never migrates, resets or replaces it.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var plans = new[]
        {
            (Id: "QL_DEMO", Username: "ql_demo", Name: "Quản lý thử nghiệm", Role: AuthConstants.Manager,
                PasswordVariable: "JEWELRY_SETUP_MANAGER_PASSWORD"),
            (Id: "BH_DEMO", Username: "ban_demo", Name: "Nhân viên bán hàng thử nghiệm", Role: AuthConstants.Sales,
                PasswordVariable: "JEWELRY_SETUP_SALES_PASSWORD"),
            (Id: "KHO_DEMO", Username: "kho_demo", Name: "Nhân viên kho thử nghiệm", Role: AuthConstants.Warehouse,
                PasswordVariable: "JEWELRY_SETUP_WAREHOUSE_PASSWORD")
        };
        var pending = new List<NguoiDung>();
        var unchanged = new List<string>();
        foreach (var plan in plans)
        {
            var matches = await db.NguoiDungs.AsNoTracking()
                .Where(x => x.MaNV == plan.Id || x.TenDangNhap == plan.Username).ToListAsync(ct);
            if (matches.Count > 0)
            {
                if (matches.Count != 1 || matches[0].MaNV != plan.Id
                    || matches[0].TenDangNhap != plan.Username || matches[0].VaiTro != plan.Role)
                    throw new InvalidOperationException($"Mã hoặc tên đăng nhập {plan.Username} đã được dùng cho tài khoản khác. Không ghi thay đổi.");
                unchanged.Add(plan.Username);
                continue;
            }
            var password = Environment.GetEnvironmentVariable(plan.PasswordVariable);
            if (string.IsNullOrWhiteSpace(password) || password.Length is < 6 or > 128)
                throw new InvalidOperationException($"Nhập mật khẩu từ 6 đến 128 ký tự cho {plan.Username} qua script tạo tài khoản.");
            var user = new NguoiDung
            {
                MaNV = plan.Id, TenDangNhap = plan.Username, TenNV = plan.Name, VaiTro = plan.Role,
                TinhTrang = AuthConstants.ActiveStatus, CoQuyenChuyenNguoc = false
            };
            user.MatKhau = hasher.HashPassword(user, password);
            pending.Add(user);
        }
        // Preflight all three accounts before any INSERT; failures roll back the whole batch.
        db.NguoiDungs.AddRange(pending);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        foreach (var user in pending)
            Console.WriteLine($"Đã tạo {user.TenDangNhap} ({AuthConstants.RoleDisplay(user.VaiTro)}).");
        foreach (var username in unchanged)
            Console.WriteLine($"Đã có {username}: giữ nguyên mật khẩu, trạng thái và quyền hiện tại.");
    }
}
