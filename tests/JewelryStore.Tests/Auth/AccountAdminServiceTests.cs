using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Auth;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Entities;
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
    public async Task ChangingEmployeeRolePreservesSeparatelyGrantedRevertRight()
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

        var result = await service.EditAsync(actor, "BAN_TEST",
            EditRequest(originalAccount, NewPassword) with { Role = AuthConstants.Warehouse },
            CancellationToken.None);

        Assert.True(result.Succeeded);
        var employee = await database.OpenContext().NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == "BAN_TEST");
        Assert.Equal("BAN_TEST", employee.MaNV);
        Assert.Equal(AuthConstants.Warehouse, employee.VaiTro);
        Assert.Equal(AuthConstants.ActiveStatus, employee.TinhTrang);
        Assert.True(employee.CoQuyenChuyenNguoc);
        Assert.NotEqual(PasswordVerificationResult.Failed,
            new PasswordHasher<NguoiDung>().VerifyHashedPassword(employee, employee.MatKhau, NewPassword));
        Assert.Equal(PasswordVerificationResult.Failed,
            new PasswordHasher<NguoiDung>().VerifyHashedPassword(employee, employee.MatKhau, AuthWebFactory.TestPassword));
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
