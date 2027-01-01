using System.Data;
using System.Security.Cryptography;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Auth;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Services.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Auth;

public sealed class AccountAdminService(ApplicationDbContext db, IPasswordHasher<NguoiDung> hasher, IClock? clock = null)
    : IAccountAdminService
{
    public async Task<AccountAdminResult> GetForEditAsync(AccountAdminActor actor, string id, CancellationToken ct)
    {
        if (!await ManagerStillAuthorizedAsync(actor, ct))
            return AccountAdminResult.Fail(ServiceErrorCode.Forbidden);
        if (string.IsNullOrWhiteSpace(id)) return AccountAdminResult.Fail(ServiceErrorCode.NotFound);

        var user = await db.NguoiDungs.AsNoTracking().Include(x => x.Quyens).SingleOrDefaultAsync(x => x.MaNV == id, ct);
        if (user is null) return AccountAdminResult.Fail(ServiceErrorCode.NotFound);
        if (!EmployeeAccountRules.IsEmployeeRole(user.VaiTro))
            return AccountAdminResult.Fail(ServiceErrorCode.Forbidden);

        return AccountAdminResult.Ok(new EditableEmployeeAccount(
            user.MaNV, user.TenNV, user.TenDangNhap, user.VaiTro, user.TinhTrang,
            EmployeeAccountRules.EditVersion(user), user.CoQuyenChuyenNguoc, StoreRights.EffectiveFor(user)));
    }

    public async Task<AccountAdminResult> CreateAsync(
        AccountAdminActor actor, CreateEmployeeAccountRequest request, CancellationToken ct)
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            if (!await ManagerStillAuthorizedAsync(actor, ct))
                return AccountAdminResult.Fail(ServiceErrorCode.Forbidden);

            var errors = EmployeeAccountRules.Validate(request).ToList();
            if (errors.Count > 0)
                return AccountAdminResult.Fail(ServiceErrorCode.ValidationError, errors.ToArray());

            if (await db.NguoiDungs.AnyAsync(x => x.MaNV == request.EmployeeId, ct))
                errors.Add(new(nameof(request.EmployeeId), "Mã nhân viên đã tồn tại (kể cả tài khoản đã nghỉ việc)."));
            if (await db.NguoiDungs.AnyAsync(x => x.TenDangNhap == request.Username, ct))
                errors.Add(new(nameof(request.Username), "Tên đăng nhập đã tồn tại."));
            var defaults = StoreRights.DefaultsFor(request.Role);
            var rights = request.Rights is null ? defaults : request.Rights.ToHashSet();
            if (request.CanRevertService && !(EmployeeAccountRules.CanHoldRevertRight(request.Role, AuthConstants.ActiveStatus)
                    && rights.Contains(StoreRights.Service)))
                errors.Add(new(nameof(request.CanRevertService), RevertNotAllowed));
            if (errors.Count > 0)
                return AccountAdminResult.Fail(ServiceErrorCode.ValidationError, errors.ToArray());

            var user = new NguoiDung
            {
                MaNV = request.EmployeeId,
                TenNV = request.FullName.Trim(),
                TenDangNhap = request.Username,
                VaiTro = request.Role,
                TinhTrang = AuthConstants.ActiveStatus,
                CoQuyenChuyenNguoc = request.CanRevertService
            };
            user.MatKhau = hasher.HashPassword(user, request.Password);
            StoreRights.Assign(user, rights);
            db.NguoiDungs.Add(user);
            LogRights(actor, user.MaNV, defaults, rights);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return AccountAdminResult.Ok();
        }
        catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex))
        {
            // The transaction has been disposed; do not retain pending writes after rollback.
            db.ChangeTracker.Clear();
            return AccountAdminResult.Fail(ServiceErrorCode.Conflict,
                new AccountAdminFieldError(string.Empty, "Thông tin vừa được thay đổi hoặc bị trùng. Vui lòng kiểm tra và thử lại."));
        }
    }

    public async Task<AccountAdminResult> EditAsync(
        AccountAdminActor actor, string id, EditEmployeeAccountRequest request, CancellationToken ct)
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            if (!await ManagerStillAuthorizedAsync(actor, ct))
                return AccountAdminResult.Fail(ServiceErrorCode.Forbidden);
            if (string.IsNullOrWhiteSpace(id)) return AccountAdminResult.Fail(ServiceErrorCode.NotFound);
            var user = await db.NguoiDungs.Include(x => x.Quyens).SingleOrDefaultAsync(x => x.MaNV == id, ct);
            if (user is null) return AccountAdminResult.Fail(ServiceErrorCode.NotFound);
            if (!EmployeeAccountRules.IsEmployeeRole(user.VaiTro))
                return AccountAdminResult.Fail(ServiceErrorCode.Forbidden);

            var errors = EmployeeAccountRules.Validate(request).ToList();
            var stale = !string.Equals(request.Version, EmployeeAccountRules.EditVersion(user), StringComparison.Ordinal);
            if (stale)
                errors.Add(new(string.Empty, "Tài khoản vừa thay đổi. Hãy đóng trang này và mở lại trước khi lưu."));
            if (await db.NguoiDungs.AnyAsync(x => x.MaNV != user.MaNV && x.TenDangNhap == request.Username, ct))
                errors.Add(new(nameof(request.Username), "Tên đăng nhập đã tồn tại."));
            var becomingActive = request.Status == AuthConstants.ActiveStatus;
            var wasActive = user.TinhTrang == AuthConstants.ActiveStatus;
            var roleChanged = user.VaiTro != request.Role;
            if (becomingActive && (!wasActive || roleChanged) && !EmployeeAccountRules.IsValidPassword(request.NewPassword))
                errors.Add(new(nameof(request.NewPassword), "Cần đặt mật khẩu mới khi đổi vai trò hoặc kích hoạt lại tài khoản."));
            if (!becomingActive && request.NewPassword is not null)
                errors.Add(new(nameof(request.NewPassword), "Chỉ đặt mật khẩu mới cho tài khoản đang làm việc."));

            var currentRights = StoreRights.EffectiveFor(user);
            var rights = request.Rights is not null ? request.Rights.ToHashSet()
                : roleChanged ? StoreRights.DefaultsFor(request.Role) : currentRights;
            var canHoldRevert = EmployeeAccountRules.CanHoldRevertRight(request.Role, request.Status)
                && rights.Contains(StoreRights.Service);
            var wasEligibleWithRevert = user.CoQuyenChuyenNguoc
                && EmployeeAccountRules.CanHoldRevertRight(user.VaiTro, user.TinhTrang);
            if (!canHoldRevert && request.CanRevertService && !wasEligibleWithRevert)
                errors.Add(new(nameof(request.CanRevertService), RevertNotAllowed));

            if (errors.Count > 0)
                return AccountAdminResult.Fail(stale ? ServiceErrorCode.Conflict : ServiceErrorCode.ValidationError, errors.ToArray());

            user.TenNV = request.FullName.Trim();
            user.TenDangNhap = request.Username;
            user.VaiTro = request.Role;
            user.TinhTrang = request.Status;
            user.CoQuyenChuyenNguoc = canHoldRevert && request.CanRevertService;
            StoreRights.Assign(user, rights);
            LogRights(actor, user.MaNV, currentRights, rights);
            if (wasActive && !becomingActive)
            {
                // Rotate to an unknown password so cookies issued before deactivation can never revive.
                user.MatKhau = hasher.HashPassword(user, Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
            }
            else if (becomingActive && request.NewPassword is not null)
            {
                user.MatKhau = hasher.HashPassword(user, request.NewPassword);
            }
            // MaNV is deliberately not editable in this feature.
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return AccountAdminResult.Ok();
        }
        catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex))
        {
            db.ChangeTracker.Clear();
            return AccountAdminResult.Fail(ServiceErrorCode.Conflict,
                new AccountAdminFieldError(string.Empty, "Tài khoản vừa thay đổi hoặc tên đăng nhập bị trùng. Hãy mở lại trang và thử lại."));
        }
    }

    private const string RevertNotAllowed =
        "Chỉ nhân viên bán hàng đang làm việc và có quyền lập phiếu dịch vụ mới được cấp quyền chuyển ngược tình trạng dịch vụ.";

    // Lưu ai đổi quyền của nhân viên nào, lúc nào, từ quyền gì sang quyền gì.
    private void LogRights(AccountAdminActor actor, string employeeId, IReadOnlySet<string> before, IReadOnlySet<string> after)
    {
        if (before.SetEquals(after)) return;
        db.NhatKyThayDoiQuyDinhs.Add(new NhatKyThayDoiQuyDinh
        {
            LoaiQuyDinh = "PHAN_QUYEN", MaDoiTuong = employeeId,
            GiaTriCu = StoreRights.Describe(before), GiaTriMoi = StoreRights.Describe(after),
            ThoiDiemCapNhat = BackendRules.VietnamNow(clock ?? new SystemClock()), MaNV_CapNhat = actor.EmployeeId!
        });
    }

    private async Task<bool> ManagerStillAuthorizedAsync(AccountAdminActor actor, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(actor.EmployeeId) || string.IsNullOrWhiteSpace(actor.PasswordVersion)) return false;
        var manager = await db.NguoiDungs.AsNoTracking().SingleOrDefaultAsync(x => x.MaNV == actor.EmployeeId, ct);
        return AccountAuthenticationService.IsActive(manager) && manager!.VaiTro == AuthConstants.Manager
            && AccountAuthenticationService.PasswordVersion(manager.MatKhau) == actor.PasswordVersion;
    }
}
