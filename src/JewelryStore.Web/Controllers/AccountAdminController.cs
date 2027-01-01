using System.Security.Claims;
using JewelryStore.Web.Models.DTOs.Auth;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.ViewModels;
using JewelryStore.Web.Services.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JewelryStore.Web.Controllers;

[Authorize(Roles = AuthConstants.Manager)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountAdminController(IAccountAdminService accounts) : Controller
{
    [HttpGet]
    public IActionResult Create() => View(new CreateEmployeeViewModel { Role = AuthConstants.Sales });

    [HttpPost]
    public async Task<IActionResult> Create(CreateEmployeeViewModel model, CancellationToken ct)
    {
        NormalizeRights(model);
        var request = new CreateEmployeeAccountRequest(
            model.EmployeeId, model.FullName, model.Username, model.Role, model.Password,
            model.Rights, model.CanRevertService);
        AddErrors(EmployeeAccountRules.Validate(request));
        if (!ModelState.IsValid) return View(model);

        var result = await accounts.CreateAsync(CurrentActor(), request, ct);
        if (!result.Succeeded) return Failure(result, model);
        TempData["Success"] = "Đã tạo tài khoản nhân viên. Hãy chuyển mật khẩu ban đầu cho nhân viên qua kênh riêng.";
        return RedirectToAction("Users", "Account");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(id)) return NotFound();
        var result = await accounts.GetForEditAsync(CurrentActor(), id, ct);
        if (!result.Succeeded) return Failure(result, new EditEmployeeViewModel { EmployeeId = id });
        var account = result.Account!;
        return View(new EditEmployeeViewModel
        {
            EmployeeId = account.EmployeeId, FullName = account.FullName, Username = account.Username,
            Role = account.Role, Status = account.Status, Version = account.Version,
            Rights = [.. account.Rights],
            CanRevertService = account.CanRevertService
                && EmployeeAccountRules.CanHoldRevertRight(account.Role, account.Status)
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit([FromRoute] string id, EditEmployeeViewModel model, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(id)) return NotFound();
        model.EmployeeId = id;
        NormalizeRights(model);
        var request = new EditEmployeeAccountRequest(
            model.FullName, model.Username, model.Role, model.Status, model.Version, model.NewPassword,
            model.CanRevertService, model.Rights);
        AddErrors(EmployeeAccountRules.Validate(request));
        if (!ModelState.IsValid)
        {
            // Preserve Forbidden/NotFound for protected/missing targets even with an invalid form.
            var target = await accounts.GetForEditAsync(CurrentActor(), id, ct);
            if (!target.Succeeded) return Failure(target, model);
            model.Rights ??= [.. target.Account!.Rights];
            return View(model);
        }

        var result = await accounts.EditAsync(CurrentActor(), id, request, ct);
        if (!result.Succeeded) return Failure(result, model);
        TempData["Success"] = "Đã lưu thông tin tài khoản nhân viên.";
        return RedirectToAction("Users", "Account");
    }

    private void NormalizeRights(EmployeeAccountFields model)
    {
        // Form không có khung quyền: để null, dịch vụ dùng quyền mặc định hoặc giữ quyền hiện có.
        model.Rights = model.RightsSubmitted ? model.Rights ?? [] : null;
        if (ModelState.TryGetValue(nameof(model.CanRevertService), out var entry) && entry.Errors.Count > 0)
        {
            ModelState.Remove(nameof(model.CanRevertService));
            model.CanRevertService = false;
            ModelState.AddModelError(nameof(model.CanRevertService), "Giá trị quyền chuyển ngược không hợp lệ.");
        }
    }

    private AccountAdminActor CurrentActor() => new(
        User.FindFirstValue(ClaimTypes.NameIdentifier), User.FindFirstValue(AuthConstants.PasswordVersionClaim));

    private IActionResult Failure(AccountAdminResult result, object model)
    {
        if (result.ErrorCode == ServiceErrorCode.Forbidden) return Forbid();
        if (result.ErrorCode == ServiceErrorCode.NotFound) return NotFound();
        AddErrors(result.FieldErrors);
        return View(model);
    }

    private void AddErrors(IEnumerable<AccountAdminFieldError> errors)
    {
        foreach (var error in errors)
        {
            if (ModelState.TryGetValue(error.Field, out var entry)
                && entry.Errors.Any(existing => existing.ErrorMessage == error.Message)) continue;
            ModelState.AddModelError(error.Field, error.Message);
        }
    }
}
