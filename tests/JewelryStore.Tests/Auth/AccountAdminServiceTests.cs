using System.ComponentModel.DataAnnotations;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Auth;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.ViewModels;
using JewelryStore.Web.Services.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Auth;

public sealed class AccountAdminServiceTests
{
    private const string InitialPassword = "Direct-initial-2026!";
    private const string NewPassword = "Direct-changed-2026!";

    [SqlServerFact]
    public async Task DirectCallsRejectMissingNonManagerAndInactiveActorsWithoutWriting()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        var database = factory.Database;
        var manager = await ActorAsync(database, "QL_TEST");
        var service = Service(database);
        var original = await service.GetForEditAsync(manager, "BAN_TEST", CancellationToken.None);
        Assert.True(original.Succeeded);
        var originalAccount = Assert.IsType<EditableEmployeeAccount>(original.Account);
        var edit = EditRequest(originalAccount) with { FullName = "Must not be saved" };
        var originalCount = await database.OpenContext().NguoiDungs.CountAsync();

        AccountAdminActor[] deniedActors =
        [
            new(null, null),
            new("NO_SUCH_EMPLOYEE", "not-a-current-version"),
            await ActorAsync(database, "BAN_TEST"),
            new("QL_TEST", null)
        ];
        foreach (var actor in deniedActors)
            await AssertDeniedForEveryOperationAsync(service, actor, edit);

        await database.OpenContext().NguoiDungs.Where(x => x.MaNV == "QL_TEST")
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.TinhTrang, EmployeeAccountRules.InactiveStatus));
        await AssertDeniedForEveryOperationAsync(service, manager, edit);

        var check = database.OpenContext();
        Assert.Equal(originalCount, await check.NguoiDungs.CountAsync());
        var employee = await check.NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == "BAN_TEST");
        Assert.Equal(originalAccount.FullName, employee.TenNV);
        Assert.Equal(originalAccount.Username, employee.TenDangNhap);
    }

    [SqlServerFact]
    public async Task ManagerPasswordChangeRevokesPreviouslyCapturedServiceActor()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        var database = factory.Database;
        var staleActor = await ActorAsync(database, "QL_TEST");
        var service = Service(database);
        var original = await service.GetForEditAsync(staleActor, "BAN_TEST", CancellationToken.None);
        Assert.True(original.Succeeded);
        var originalAccount = Assert.IsType<EditableEmployeeAccount>(original.Account);
        var originalCount = await database.OpenContext().NguoiDungs.CountAsync();

        var change = database.OpenContext();
        var manager = await change.NguoiDungs.SingleAsync(x => x.MaNV == "QL_TEST");
        manager.MatKhau = new PasswordHasher<NguoiDung>().HashPassword(manager, NewPassword);
        await change.SaveChangesAsync();

        await AssertDeniedForEveryOperationAsync(service, staleActor,
            EditRequest(originalAccount) with { FullName = "Stale actor must not write" });
        var currentActor = await ActorAsync(database, "QL_TEST");
        Assert.True((await service.GetForEditAsync(currentActor, "BAN_TEST", CancellationToken.None)).Succeeded);

        var check = database.OpenContext();
        Assert.Equal(originalCount, await check.NguoiDungs.CountAsync());
        Assert.Equal(originalAccount.FullName,
            await check.NguoiDungs.Where(x => x.MaNV == "BAN_TEST").Select(x => x.TenNV).SingleAsync());
    }

    [SqlServerFact]
    public async Task ChangingSalesRoleToWarehouseClearsRevertRight()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        var database = factory.Database;
        await database.OpenContext().NguoiDungs.Where(x => x.MaNV == "BAN_TEST")
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.CoQuyenChuyenNguoc, true));
        var actor = await ActorAsync(database, "QL_TEST");
        var service = Service(database);
        var original = await service.GetForEditAsync(actor, "BAN_TEST", CancellationToken.None);
        Assert.True(original.Succeeded);
        var originalAccount = Assert.IsType<EditableEmployeeAccount>(original.Account);
        Assert.True(originalAccount.CanRevertService);

        // Even if caller leaves CanRevertService = true from the loaded form, switching away from sales clears it.
        var result = await service.EditAsync(actor, "BAN_TEST",
            EditRequest(originalAccount, NewPassword) with { Role = AuthConstants.Warehouse },
            CancellationToken.None);

        Assert.True(result.Succeeded);
        var employee = await database.OpenContext().NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == "BAN_TEST");
        Assert.Equal("BAN_TEST", employee.MaNV);
        Assert.Equal(AuthConstants.Warehouse, employee.VaiTro);
        Assert.Equal(AuthConstants.ActiveStatus, employee.TinhTrang);
        Assert.False(employee.CoQuyenChuyenNguoc);
        Assert.NotEqual(PasswordVerificationResult.Failed,
            new PasswordHasher<NguoiDung>().VerifyHashedPassword(employee, employee.MatKhau, NewPassword));
        Assert.Equal(PasswordVerificationResult.Failed,
            new PasswordHasher<NguoiDung>().VerifyHashedPassword(employee, employee.MatKhau, AuthWebFactory.TestPassword));
    }

    [SqlServerFact]
    public async Task DeactivatingSalesEmployeeClearsRevertRightAndReactivationDoesNotRestoreIt()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        var database = factory.Database;
        await database.OpenContext().NguoiDungs.Where(x => x.MaNV == "BAN_TEST")
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.CoQuyenChuyenNguoc, true));
        var actor = await ActorAsync(database, "QL_TEST");
        var service = Service(database);
        var original = await service.GetForEditAsync(actor, "BAN_TEST", CancellationToken.None);
        Assert.True(original.Succeeded);
        var originalAccount = Assert.IsType<EditableEmployeeAccount>(original.Account);
        Assert.True(originalAccount.CanRevertService);

        var deactivated = await service.EditAsync(actor, "BAN_TEST",
            EditRequest(originalAccount) with { Status = EmployeeAccountRules.InactiveStatus },
            CancellationToken.None);

        Assert.True(deactivated.Succeeded);
        var inactive = await database.OpenContext().NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == "BAN_TEST");
        Assert.Equal(EmployeeAccountRules.InactiveStatus, inactive.TinhTrang);
        Assert.False(inactive.CoQuyenChuyenNguoc);

        var reloaded = await service.GetForEditAsync(actor, "BAN_TEST", CancellationToken.None);
        Assert.True(reloaded.Succeeded);
        var reloadedAccount = Assert.IsType<EditableEmployeeAccount>(reloaded.Account);
        Assert.False(reloadedAccount.CanRevertService);

        var reactivated = await service.EditAsync(actor, "BAN_TEST",
            EditRequest(reloadedAccount, NewPassword) with { Status = AuthConstants.ActiveStatus },
            CancellationToken.None);

        Assert.True(reactivated.Succeeded);
        var activeAgain = await database.OpenContext().NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == "BAN_TEST");
        Assert.Equal(AuthConstants.ActiveStatus, activeAgain.TinhTrang);
        Assert.False(activeAgain.CoQuyenChuyenNguoc);
    }

    [SqlServerFact]
    public async Task WarehouseAndInactiveAccountsCannotBeGrantedRevertRightWhileActiveSalesCan()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        var database = factory.Database;
        var actor = await ActorAsync(database, "QL_TEST");
        var service = Service(database);

        // 1. Active warehouse employee cannot be granted CanRevertService.
        var khoAccount = Assert.IsType<EditableEmployeeAccount>(
            (await service.GetForEditAsync(actor, "KHO_TEST", CancellationToken.None)).Account);
        var khoGrant = await service.EditAsync(actor, "KHO_TEST",
            EditRequest(khoAccount) with { CanRevertService = true }, CancellationToken.None);
        Assert.False(khoGrant.Succeeded);
        Assert.Equal(ServiceErrorCode.ValidationError, khoGrant.ErrorCode);
        var khoError = Assert.Single(khoGrant.FieldErrors);
        Assert.Equal(nameof(EditEmployeeAccountRequest.CanRevertService), khoError.Field);
        Assert.Contains("nhân viên bán hàng đang làm việc", khoError.Message);
        Assert.False(await database.OpenContext().NguoiDungs.AsNoTracking()
            .Where(x => x.MaNV == "KHO_TEST").Select(x => x.CoQuyenChuyenNguoc).SingleAsync());

        // 2. Active sales without revert right cannot explicitly grant it while switching to warehouse or deactivating.
        var banAccount = Assert.IsType<EditableEmployeeAccount>(
            (await service.GetForEditAsync(actor, "BAN_TEST", CancellationToken.None)).Account);
        Assert.False(banAccount.CanRevertService);

        var switchWithGrant = await service.EditAsync(actor, "BAN_TEST",
            EditRequest(banAccount, NewPassword) with { Role = AuthConstants.Warehouse, CanRevertService = true },
            CancellationToken.None);
        Assert.False(switchWithGrant.Succeeded);
        Assert.Equal(ServiceErrorCode.ValidationError, switchWithGrant.ErrorCode);
        Assert.Equal(nameof(EditEmployeeAccountRequest.CanRevertService), Assert.Single(switchWithGrant.FieldErrors).Field);

        var deactivateWithGrant = await service.EditAsync(actor, "BAN_TEST",
            EditRequest(banAccount) with { Status = EmployeeAccountRules.InactiveStatus, CanRevertService = true },
            CancellationToken.None);
        Assert.False(deactivateWithGrant.Succeeded);
        Assert.Equal(ServiceErrorCode.ValidationError, deactivateWithGrant.ErrorCode);
        Assert.Equal(nameof(EditEmployeeAccountRequest.CanRevertService), Assert.Single(deactivateWithGrant.FieldErrors).Field);

        // 3. Active sales CAN be granted and revoked CanRevertService.
        var granted = await service.EditAsync(actor, "BAN_TEST",
            EditRequest(banAccount) with { CanRevertService = true }, CancellationToken.None);
        Assert.True(granted.Succeeded);
        Assert.True(await database.OpenContext().NguoiDungs.AsNoTracking()
            .Where(x => x.MaNV == "BAN_TEST").Select(x => x.CoQuyenChuyenNguoc).SingleAsync());

        var grantedAccount = Assert.IsType<EditableEmployeeAccount>(
            (await service.GetForEditAsync(actor, "BAN_TEST", CancellationToken.None)).Account);
        var revoked = await service.EditAsync(actor, "BAN_TEST",
            EditRequest(grantedAccount) with { CanRevertService = false }, CancellationToken.None);
        Assert.True(revoked.Succeeded);
        Assert.False(await database.OpenContext().NguoiDungs.AsNoTracking()
            .Where(x => x.MaNV == "BAN_TEST").Select(x => x.CoQuyenChuyenNguoc).SingleAsync());

        // 4. Already-resigned sales account cannot be granted CanRevertService.
        var revokedAccount = Assert.IsType<EditableEmployeeAccount>(
            (await service.GetForEditAsync(actor, "BAN_TEST", CancellationToken.None)).Account);
        Assert.True((await service.EditAsync(actor, "BAN_TEST",
            EditRequest(revokedAccount) with { Status = EmployeeAccountRules.InactiveStatus }, CancellationToken.None)).Succeeded);
        var resignedAccount = Assert.IsType<EditableEmployeeAccount>(
            (await service.GetForEditAsync(actor, "BAN_TEST", CancellationToken.None)).Account);
        var resignedGrant = await service.EditAsync(actor, "BAN_TEST",
            EditRequest(resignedAccount) with { CanRevertService = true }, CancellationToken.None);
        Assert.False(resignedGrant.Succeeded);
        Assert.Equal(ServiceErrorCode.ValidationError, resignedGrant.ErrorCode);
        Assert.Equal(nameof(EditEmployeeAccountRequest.CanRevertService), Assert.Single(resignedGrant.FieldErrors).Field);
        Assert.False(await database.OpenContext().NguoiDungs.AsNoTracking()
            .Where(x => x.MaNV == "BAN_TEST").Select(x => x.CoQuyenChuyenNguoc).SingleAsync());
    }

    [SqlServerFact]
    public async Task CreateAsyncAndEditAsyncCheckAuthorizationBeforeValidatingPayload()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        var database = factory.Database;
        var manager = await ActorAsync(database, "QL_TEST");
        var service = Service(database);
        var originalCount = await database.OpenContext().NguoiDungs.CountAsync();
        var invalidCreate = new CreateEmployeeAccountRequest("", "   ", "invalid user!", AuthConstants.Manager, "123");
        var invalidEdit = new EditEmployeeAccountRequest("   ", "invalid user!", AuthConstants.Manager, "Invalid", "abc", "123", true);

        AccountAdminActor[] unauthorizedActors =
        [
            new(null, null),
            await ActorAsync(database, "BAN_TEST"),
            new("QL_TEST", "stale-password-version")
        ];
        foreach (var actor in unauthorizedActors)
        {
            var createResult = await service.CreateAsync(actor, invalidCreate, CancellationToken.None);
            Assert.False(createResult.Succeeded);
            Assert.Equal(ServiceErrorCode.Forbidden, createResult.ErrorCode);
            Assert.Empty(createResult.FieldErrors);

            var editResult = await service.EditAsync(actor, "", invalidEdit, CancellationToken.None);
            Assert.False(editResult.Succeeded);
            Assert.Equal(ServiceErrorCode.Forbidden, editResult.ErrorCode);
            Assert.Empty(editResult.FieldErrors);
        }

        // Authorized manager with invalid payload still receives ValidationError.
        var managerInvalid = await service.CreateAsync(manager, invalidCreate, CancellationToken.None);
        Assert.False(managerInvalid.Succeeded);
        Assert.Equal(ServiceErrorCode.ValidationError, managerInvalid.ErrorCode);
        Assert.NotEmpty(managerInvalid.FieldErrors);

        // Inactive manager with invalid payload receives Forbidden rather than ValidationError.
        await database.OpenContext().NguoiDungs.Where(x => x.MaNV == "QL_TEST")
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.TinhTrang, EmployeeAccountRules.InactiveStatus));
        var inactiveCreate = await service.CreateAsync(manager, invalidCreate, CancellationToken.None);
        Assert.False(inactiveCreate.Succeeded);
        Assert.Equal(ServiceErrorCode.Forbidden, inactiveCreate.ErrorCode);
        Assert.Equal(originalCount, await database.OpenContext().NguoiDungs.CountAsync());
    }

    [Fact]
    public void AllEmployeeAccountViewModelValidationAttributesDefineVietnameseErrorMessages()
    {
        foreach (var type in new[] { typeof(CreateEmployeeViewModel), typeof(EditEmployeeViewModel) })
        {
            foreach (var prop in type.GetProperties())
            {
                var attributes = prop.GetCustomAttributes(typeof(ValidationAttribute), inherit: true)
                    .Cast<ValidationAttribute>()
                    .Where(attr => attr is not DataTypeAttribute);
                foreach (var attribute in attributes)
                {
                    var message = attribute.ErrorMessage;
                    Assert.False(string.IsNullOrWhiteSpace(message),
                        $"{type.Name}.{prop.Name} [{attribute.GetType().Name}] is missing ErrorMessage.");
                    Assert.DoesNotContain("The field", message!, StringComparison.OrdinalIgnoreCase);
                }
            }
        }
    }

    [SqlServerFact]
    public async Task OutOfBandRevertRightChangeMakesTheExistingEditVersionStale()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        var database = factory.Database;
        var actor = await ActorAsync(database, "QL_TEST");
        var service = Service(database);
        var original = await service.GetForEditAsync(actor, "BAN_TEST", CancellationToken.None);
        Assert.True(original.Succeeded);
        var originalAccount = Assert.IsType<EditableEmployeeAccount>(original.Account);
        var oldPasswordHash = await database.OpenContext().NguoiDungs.Where(x => x.MaNV == "BAN_TEST")
            .Select(x => x.MatKhau).SingleAsync();

        await database.OpenContext().NguoiDungs.Where(x => x.MaNV == "BAN_TEST")
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.CoQuyenChuyenNguoc, true));
        var result = await service.EditAsync(actor, "BAN_TEST",
            EditRequest(originalAccount) with { FullName = "Stale form must not overwrite" },
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, result.ErrorCode);
        var employee = await database.OpenContext().NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == "BAN_TEST");
        Assert.True(employee.CoQuyenChuyenNguoc);
        Assert.Equal(originalAccount.FullName, employee.TenNV);
        Assert.Equal(originalAccount.Username, employee.TenDangNhap);
        Assert.Equal(oldPasswordHash, employee.MatKhau);
        Assert.NotEqual(originalAccount.Version, EmployeeAccountRules.EditVersion(employee));
    }

    [SqlServerFact]
    public async Task DirectWritesValidateNamesAndPasswordsWithoutMvcModelBinding()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        var database = factory.Database;
        var actor = await ActorAsync(database, "QL_TEST");
        var service = Service(database);
        var original = await service.GetForEditAsync(actor, "BAN_TEST", CancellationToken.None);
        Assert.True(original.Succeeded);
        var originalAccount = Assert.IsType<EditableEmployeeAccount>(original.Account);
        var originalCount = await database.OpenContext().NguoiDungs.CountAsync();
        var oldPasswordHash = await database.OpenContext().NguoiDungs.Where(x => x.MaNV == "BAN_TEST")
            .Select(x => x.MatKhau).SingleAsync();

        CreateEmployeeAccountRequest[] invalidCreates =
        [
            NewEmployee() with { FullName = " \t\r\n " },
            NewEmployee() with { FullName = new string('x', 101) },
            NewEmployee() with { Password = "      " },
            NewEmployee() with { Password = new string('x', 129) }
        ];
        foreach (var request in invalidCreates)
        {
            var result = await service.CreateAsync(actor, request, CancellationToken.None);
            Assert.False(result.Succeeded);
            Assert.Equal(ServiceErrorCode.ValidationError, result.ErrorCode);
            Assert.NotEmpty(result.FieldErrors);
        }

        var validEdit = EditRequest(originalAccount);
        EditEmployeeAccountRequest[] invalidEdits =
        [
            validEdit with { FullName = " \t\r\n " },
            validEdit with { FullName = new string('x', 101) },
            validEdit with { NewPassword = "      " },
            validEdit with { NewPassword = new string('x', 129) }
        ];
        foreach (var request in invalidEdits)
        {
            var result = await service.EditAsync(actor, "BAN_TEST", request, CancellationToken.None);
            Assert.False(result.Succeeded);
            Assert.Equal(ServiceErrorCode.ValidationError, result.ErrorCode);
            Assert.NotEmpty(result.FieldErrors);
        }

        var check = database.OpenContext();
        Assert.Equal(originalCount, await check.NguoiDungs.CountAsync());
        Assert.False(await check.NguoiDungs.AnyAsync(x => x.MaNV == "NV_DIRECT"));
        var employee = await check.NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == "BAN_TEST");
        Assert.Equal(originalAccount.FullName, employee.TenNV);
        Assert.Equal(originalAccount.Username, employee.TenDangNhap);
        Assert.Equal(oldPasswordHash, employee.MatKhau);
    }

    private static AccountAdminService Service(TestDatabase database) =>
        new(database.OpenContext(), new PasswordHasher<NguoiDung>());

    private static async Task<AccountAdminActor> ActorAsync(TestDatabase database, string id)
    {
        var user = await database.OpenContext().NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == id);
        return new(user.MaNV, AccountAuthenticationService.PasswordVersion(user.MatKhau));
    }

    private static CreateEmployeeAccountRequest NewEmployee() =>
        new("NV_DIRECT", "Nhân viên kiểm thử trực tiếp", "direct_staff", AuthConstants.Sales, InitialPassword);

    private static EditEmployeeAccountRequest EditRequest(EditableEmployeeAccount employee, string? password = null) =>
        new(employee.FullName, employee.Username, employee.Role, employee.Status, employee.Version, password,
            employee.CanRevertService);

    private static async Task AssertDeniedForEveryOperationAsync(AccountAdminService service,
        AccountAdminActor actor, EditEmployeeAccountRequest edit)
    {
        AccountAdminResult[] results =
        [
            await service.GetForEditAsync(actor, "BAN_TEST", CancellationToken.None),
            await service.CreateAsync(actor, NewEmployee(), CancellationToken.None),
            await service.EditAsync(actor, "BAN_TEST", edit, CancellationToken.None)
        ];
        Assert.All(results, result =>
        {
            Assert.False(result.Succeeded);
            Assert.Equal(ServiceErrorCode.Forbidden, result.ErrorCode);
        });
    }
}
