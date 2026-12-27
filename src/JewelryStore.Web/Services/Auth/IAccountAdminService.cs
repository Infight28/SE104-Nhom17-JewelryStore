using JewelryStore.Web.Models.DTOs.Auth;

namespace JewelryStore.Web.Services.Auth;

public interface IAccountAdminService
{
    Task<AccountAdminResult> GetForEditAsync(AccountAdminActor actor, string id, CancellationToken ct);
    Task<AccountAdminResult> CreateAsync(AccountAdminActor actor, CreateEmployeeAccountRequest request, CancellationToken ct);
    Task<AccountAdminResult> EditAsync(AccountAdminActor actor, string id, EditEmployeeAccountRequest request, CancellationToken ct);
}
