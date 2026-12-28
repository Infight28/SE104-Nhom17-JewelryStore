using System.Data;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Auth;

// One-shot operator command; never exposed through HTTP and never run automatically on startup.
public static class InitialManagerSetup
{
    public static async Task<bool> RunAsync(IServiceProvider services, string? employeeId, string? fullName,
        string? username, string? password, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<NguoiDung>>();
        // A real schema must already exist. No migrations, resets or automatic account recovery.
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var managers = await db.NguoiDungs.AsNoTracking().Where(x => x.VaiTro == AuthConstants.Manager).ToListAsync(ct);
        if (managers.Count > 0)
        {
            if (!managers.Any(AccountAuthenticationService.IsActive))
                throw new InvalidOperationException("Đã có tài khoản quản lý nhưng không còn hoạt động. Không tự động khôi phục hoặc tạo quản lý mới.");
            return false;
        }
        if (!EmployeeAccountRules.IsValidIdentifier(employeeId, 20) || !EmployeeAccountRules.IsValidIdentifier(username, 50)
            || string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length > 100 || !EmployeeAccountRules.IsValidPassword(password))
            throw new InvalidOperationException("Thông tin quản lý hoặc mật khẩu không hợp lệ. Kiểm tra các biến khởi tạo.");
        if (await db.NguoiDungs.AnyAsync(x => x.MaNV == employeeId || x.TenDangNhap == username, ct))
            throw new InvalidOperationException("Mã hoặc tên đăng nhập đã tồn tại. Không ghi đè tài khoản hiện có.");
        var manager = new NguoiDung
        {
            MaNV = employeeId!, TenNV = fullName.Trim(), TenDangNhap = username!, VaiTro = AuthConstants.Manager,
            TinhTrang = AuthConstants.ActiveStatus, CoQuyenChuyenNguoc = false
        };
        manager.MatKhau = hasher.HashPassword(manager, password!);
        db.NguoiDungs.Add(manager);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }
}
