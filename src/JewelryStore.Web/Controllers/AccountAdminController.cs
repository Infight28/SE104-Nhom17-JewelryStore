using System.Data;
using System.Security.Claims;
using System.Security.Cryptography;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.ViewModels;
using JewelryStore.Web.Services.Auth;
using JewelryStore.Web.Services.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Controllers;

[Authorize(Roles = AuthConstants.Manager)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountAdminController(ApplicationDbContext db, IPasswordHasher<NguoiDung> hasher) : Controller
{
    [HttpGet]
    public IActionResult Create() => View(new CreateEmployeeViewModel { Role = AuthConstants.Sales });

    [HttpPost]
    public async Task<IActionResult> Create(CreateEmployeeViewModel model, CancellationToken ct)
    {
        if (!EmployeeAccountRules.IsEmployeeRole(model.Role))
            ModelState.AddModelError(nameof(model.Role), "Chỉ được cấp vai trò nhân viên bán hàng hoặc nhân viên kho.");
        if (!EmployeeAccountRules.IsValidIdentifier(model.EmployeeId, 20))
            ModelState.AddModelError(nameof(model.EmployeeId), "Mã nhân viên không hợp lệ.");
        if (!EmployeeAccountRules.IsValidIdentifier(model.Username, 50))
            ModelState.AddModelError(nameof(model.Username), "Tên đăng nhập không hợp lệ.");
        if (!EmployeeAccountRules.IsValidPassword(model.Password))
            ModelState.AddModelError(nameof(model.Password), "Mật khẩu phải có từ 6 đến 128 ký tự và không được chỉ chứa khoảng trắng.");
        if (!ModelState.IsValid) return View(model);

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            if (!await ManagerStillAuthorizedAsync(ct)) return Forbid();
            if (await db.NguoiDungs.AnyAsync(x => x.MaNV == model.EmployeeId, ct))
                ModelState.AddModelError(nameof(model.EmployeeId), "Mã nhân viên đã tồn tại (kể cả tài khoản đã nghỉ việc).");
            if (await db.NguoiDungs.AnyAsync(x => x.TenDangNhap == model.Username, ct))
                ModelState.AddModelError(nameof(model.Username), "Tên đăng nhập đã tồn tại.");
            if (!ModelState.IsValid) return View(model);

            var user = new NguoiDung
            {
                MaNV = model.EmployeeId, TenNV = model.FullName.Trim(), TenDangNhap = model.Username,
                VaiTro = model.Role, TinhTrang = AuthConstants.ActiveStatus, CoQuyenChuyenNguoc = false
            };
            user.MatKhau = hasher.HashPassword(user, model.Password);
            db.NguoiDungs.Add(user);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            TempData["Success"] = "Đã tạo tài khoản nhân viên. Hãy chuyển mật khẩu ban đầu cho nhân viên qua kênh riêng.";
            return RedirectToAction("Users", "Account");
        }
        catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex))
        {
            ModelState.AddModelError(string.Empty, "Thông tin vừa được thay đổi hoặc bị trùng. Vui lòng kiểm tra và thử lại.");
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(id)) return NotFound();
        var user = await db.NguoiDungs.AsNoTracking().SingleOrDefaultAsync(x => x.MaNV == id, ct);
        if (user is null) return NotFound();
        if (!EmployeeAccountRules.IsEmployeeRole(user.VaiTro)) return Forbid();
        return View(new EditEmployeeViewModel
        {
            EmployeeId = user.MaNV, FullName = user.TenNV, Username = user.TenDangNhap,
            Role = user.VaiTro, Status = user.TinhTrang, Version = EmployeeAccountRules.EditVersion(user)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit([FromRoute] string id, EditEmployeeViewModel model, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(id)) return NotFound();
        model.EmployeeId = id;
        if (!EmployeeAccountRules.IsEmployeeRole(model.Role))
            ModelState.AddModelError(nameof(model.Role), "Chỉ được chọn vai trò nhân viên bán hàng hoặc nhân viên kho.");
        if (!EmployeeAccountRules.IsValidStatus(model.Status))
            ModelState.AddModelError(nameof(model.Status), "Tình trạng tài khoản không hợp lệ.");
        if (!EmployeeAccountRules.IsValidIdentifier(model.Username, 50))
            ModelState.AddModelError(nameof(model.Username), "Tên đăng nhập không hợp lệ.");
        if (model.NewPassword is not null && !EmployeeAccountRules.IsValidPassword(model.NewPassword))
            ModelState.AddModelError(nameof(model.NewPassword), "Mật khẩu phải có từ 6 đến 128 ký tự và không được chỉ chứa khoảng trắng.");
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            if (!await ManagerStillAuthorizedAsync(ct)) return Forbid();
            var user = await db.NguoiDungs.SingleOrDefaultAsync(x => x.MaNV == id, ct);
            if (user is null) return NotFound();
            if (!EmployeeAccountRules.IsEmployeeRole(user.VaiTro)) return Forbid();
            model.EmployeeId = user.MaNV;
            if (!string.Equals(model.Version, EmployeeAccountRules.EditVersion(user), StringComparison.Ordinal))
                ModelState.AddModelError(string.Empty, "Tài khoản vừa thay đổi. Hãy đóng trang này và mở lại trước khi lưu.");
            if (await db.NguoiDungs.AnyAsync(x => x.MaNV != user.MaNV && x.TenDangNhap == model.Username, ct))
                ModelState.AddModelError(nameof(model.Username), "Tên đăng nhập đã tồn tại.");
            var becomingActive = model.Status == AuthConstants.ActiveStatus;
            var wasActive = user.TinhTrang == AuthConstants.ActiveStatus;
            var roleChanged = user.VaiTro != model.Role;
            if (becomingActive && (!wasActive || roleChanged) && !EmployeeAccountRules.IsValidPassword(model.NewPassword))
                ModelState.AddModelError(nameof(model.NewPassword), "Cần đặt mật khẩu mới khi đổi vai trò hoặc kích hoạt lại tài khoản.");
            if (!becomingActive && model.NewPassword is not null)
                ModelState.AddModelError(nameof(model.NewPassword), "Chỉ đặt mật khẩu mới cho tài khoản đang làm việc.");
            if (!ModelState.IsValid) return View(model);

            user.TenNV = model.FullName.Trim();
            user.TenDangNhap = model.Username;
            user.VaiTro = model.Role;
            user.TinhTrang = model.Status;
            if (wasActive && !becomingActive)
            {
                // Rotate to an unknown password so cookies issued before deactivation can never revive.
                user.MatKhau = hasher.HashPassword(user, Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
            }
            else if (becomingActive && model.NewPassword is not null)
            {
                user.MatKhau = hasher.HashPassword(user, model.NewPassword);
            }
            // MaNV and CoQuyenChuyenNguoc are deliberately not editable in this feature.
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            TempData["Success"] = "Đã lưu thông tin tài khoản nhân viên.";
            return RedirectToAction("Users", "Account");
        }
        catch (Exception ex) when (DatabaseWriteConflicts.IsWriteConflict(ex))
        {
            ModelState.AddModelError(string.Empty, "Tài khoản vừa thay đổi hoặc tên đăng nhập bị trùng. Hãy mở lại trang và thử lại.");
            return View(model);
        }
    }

    private async Task<bool> ManagerStillAuthorizedAsync(CancellationToken ct)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var version = User.FindFirstValue(AuthConstants.PasswordVersionClaim);
        var manager = string.IsNullOrWhiteSpace(id) ? null : await db.NguoiDungs.AsNoTracking()
            .SingleOrDefaultAsync(x => x.MaNV == id, ct);
        return AccountAuthenticationService.IsActive(manager) && manager!.VaiTro == AuthConstants.Manager
            && AccountAuthenticationService.PasswordVersion(manager.MatKhau) == version;
    }
}
