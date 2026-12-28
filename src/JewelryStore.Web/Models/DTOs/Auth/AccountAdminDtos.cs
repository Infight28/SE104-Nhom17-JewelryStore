using JewelryStore.Web.Models.DTOs.Common;

namespace JewelryStore.Web.Models.DTOs.Auth;

// Constructed from the authenticated principal, never from submitted form fields.
public sealed record AccountAdminActor(string? EmployeeId, string? PasswordVersion);

public sealed record CreateEmployeeAccountRequest(
    string EmployeeId, string FullName, string Username, string Role, string Password);

public sealed record EditEmployeeAccountRequest(
    string FullName, string Username, string Role, string Status, string Version, string? NewPassword,
    bool CanRevertService);

// A read model deliberately excludes the password hash.
public sealed record EditableEmployeeAccount(
    string EmployeeId, string FullName, string Username, string Role, string Status, string Version,
    bool CanRevertService);

public sealed record AccountAdminFieldError(string Field, string Message);

public sealed class AccountAdminResult
{
    public bool Succeeded => ErrorCode == ServiceErrorCode.None;
    public ServiceErrorCode ErrorCode { get; private init; }
    public EditableEmployeeAccount? Account { get; private init; }
    public IReadOnlyList<AccountAdminFieldError> FieldErrors { get; private init; } = [];

    public static AccountAdminResult Ok(EditableEmployeeAccount? account = null) => new() { Account = account };

    public static AccountAdminResult Fail(ServiceErrorCode code, params AccountAdminFieldError[] errors) =>
        new() { ErrorCode = code, FieldErrors = errors };
}
