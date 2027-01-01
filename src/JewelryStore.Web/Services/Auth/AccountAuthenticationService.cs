using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Auth;

public sealed class AccountAuthenticationService(
    ApplicationDbContext db, IPasswordHasher<NguoiDung> hasher)
{
    public async Task<NguoiDung?> AuthenticateAsync(string username, string password, CancellationToken ct)
    {
        username = username.Trim();
        if (username.Length is 0 or > 50 || password.Length is 0 or > 128)
            return null;

        var user = await db.NguoiDungs.AsNoTracking()
            .SingleOrDefaultAsync(x => x.TenDangNhap == username, ct);
        if (!IsActive(user)) return null;
        var verified = Verify(user!, password);
        if (verified == PasswordVerificationResult.Failed) return null;

        if (verified == PasswordVerificationResult.SuccessRehashNeeded)
        {
            var oldHash = user!.MatKhau;
            var newHash = hasher.HashPassword(user, password);
            // Do not overwrite a simultaneous password reset, role change or deactivation.
            var changed = await db.NguoiDungs.Where(x => x.MaNV == user.MaNV
                    && x.MatKhau == oldHash && x.VaiTro == user.VaiTro
                    && x.TinhTrang == AuthConstants.ActiveStatus)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.MatKhau, newHash), ct);
            if (changed != 1) return null;
            user.MatKhau = newHash;
        }
        return user;
    }

    public async Task<(NguoiDung? User, string? Error)> ChangePasswordAsync(
        string employeeId, string currentPassword, string newPassword, CancellationToken ct)
    {
        if (!EmployeeAccountRules.IsValidPassword(newPassword))
            return (null, "Mật khẩu mới phải có từ 6 đến 128 ký tự và không được chỉ chứa khoảng trắng.");
        if (currentPassword.Length is 0 or > 128)
            return (null, "Mật khẩu hiện tại không đúng.");

        var user = await db.NguoiDungs.AsNoTracking().SingleOrDefaultAsync(x => x.MaNV == employeeId, ct);
        if (!IsActive(user)) return (null, "Tài khoản không còn hoạt động. Vui lòng đăng nhập lại.");
        if (Verify(user!, currentPassword) == PasswordVerificationResult.Failed)
            return (null, "Mật khẩu hiện tại không đúng.");

        var oldHash = user!.MatKhau;
        var newHash = hasher.HashPassword(user, newPassword);
        var changed = await db.NguoiDungs.Where(x => x.MaNV == employeeId && x.MatKhau == oldHash
                && x.VaiTro == user.VaiTro && x.TinhTrang == AuthConstants.ActiveStatus)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.MatKhau, newHash), ct);
        if (changed != 1)
            return (null, "Tài khoản vừa thay đổi. Vui lòng đăng nhập lại và kiểm tra.");
        user.MatKhau = newHash;
        return (user, null);
    }

    public static bool IsActive(NguoiDung? user) => user is not null
        && user.TinhTrang == AuthConstants.ActiveStatus && AuthConstants.IsKnownRole(user.VaiTro);

    private PasswordVerificationResult Verify(NguoiDung user, string password)
    {
        try { return hasher.VerifyHashedPassword(user, user.MatKhau, password); }
        catch (FormatException) { return PasswordVerificationResult.Failed; }
        catch (ArgumentException) { return PasswordVerificationResult.Failed; }
    }

    // The existing schema has no security-stamp column. A version derived from the stored
    // hash invalidates old cookies after a password change without putting that hash in a claim.
    public static string PasswordVersion(string hash) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(hash)));

    public static ClaimsPrincipal CreatePrincipal(NguoiDung user, IEnumerable<string>? rights = null) => new(new ClaimsIdentity(
        new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.MaNV),
            new Claim(ClaimTypes.Name, user.TenNV),
            new Claim(ClaimTypes.Role, user.VaiTro),
            new Claim(AuthConstants.UsernameClaim, user.TenDangNhap),
            new Claim(AuthConstants.PasswordVersionClaim, PasswordVersion(user.MatKhau))
        }.Concat((rights ?? []).Select(right => new Claim(AuthConstants.RightClaim, right))), AuthConstants.Scheme));
}
