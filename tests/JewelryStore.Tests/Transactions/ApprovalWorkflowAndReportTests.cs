using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Transactions;

public class ApprovalWorkflowAndReportTests
{
    [Fact]
    public async Task ApprovalWorkflow_EnforcesSeparationOfDuties_RejectRestoresStock_AndLocksApprovedVoucher()
    {
        await using var ctx = await SalesInventoryTestContext.CreateAsync();
        var (_, _, _, _, _, ringProduct, _, customer) = await ctx.SeedMinimalAsync();

        // NV Bán hàng lập 2 phiếu bán: phiếu 1 sẽ được duyệt, phiếu 2 sẽ bị từ chối
        ctx.CurrentUser.UseSalesStaff();
        var sale1 = await ctx.SaleService.CreateAsync(new CreateSaleReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            CustomerId = customer.Id,
            PaymentMethod = PaymentMethod.Cash,
            ReceivedAmount = 6_000_000m,
            Lines = [new SaleReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 1m }]
        });
        var sale2 = await ctx.SaleService.CreateAsync(new CreateSaleReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            CustomerId = customer.Id,
            PaymentMethod = PaymentMethod.Cash,
            ReceivedAmount = 12_000_000m,
            Lines = [new SaleReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 2m }]
        });
        Assert.True(sale1.Succeeded);
        Assert.True(sale2.Succeeded);
        Assert.Equal(2m, (await ctx.Db.Products.AsNoTracking().SingleAsync(p => p.Id == ringProduct.Id)).CurrentStock);

        // Chặn tự duyệt: kể cả tài khoản được cấp quyền duyệt cũng không thể duyệt phiếu do chính mình lập
        ctx.CurrentUser.Current = new ActorContext
        {
            UserId = "NV002",
            FullName = "Trần Thảo Vy",
            Role = UserRole.SalesStaff,
            CanCreateSale = true,
            CanApproveVouchers = true
        };
        var selfApprove = await ctx.ApprovalService.ApproveAsync(VoucherKind.Sale, sale1.Data!.Id);
        Assert.False(selfApprove.Succeeded);
        Assert.Equal(ServiceErrorCode.Forbidden, selfApprove.ErrorCode);

        // Quản lý duyệt phiếu 1 -> thành công
        ctx.CurrentUser.UseManager();
        var approveRes = await ctx.ApprovalService.ApproveAsync(VoucherKind.Sale, sale1.Data.Id);
        Assert.True(approveRes.Succeeded);

        // Phiếu 1 đã duyệt -> NV Bán hàng không thể sửa hay hủy nữa
        ctx.CurrentUser.UseSalesStaff();
        var editApproved = await ctx.SaleService.UpdateAsync(sale1.Data.Id, new UpdateSaleReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            CustomerId = customer.Id,
            PaymentMethod = PaymentMethod.Cash,
            ReceivedAmount = 6_000_000m,
            Lines = [new SaleReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 1m }]
        });
        Assert.False(editApproved.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, editApproved.ErrorCode);

        // Quản lý từ chối phiếu 2 thiếu lý do -> chặn
        ctx.CurrentUser.UseManager();
        var badReject = await ctx.ApprovalService.RejectAsync(VoucherKind.Sale, sale2.Data!.Id, new RejectVoucherRequest { Reason = "ab" });
        Assert.False(badReject.Succeeded);
        Assert.Equal(ServiceErrorCode.ValidationError, badReject.ErrorCode);

        // Quản lý từ chối phiếu 2 có lý do -> trạng thái Từ chối & hoàn tồn từ 2 -> 4
        var okReject = await ctx.ApprovalService.RejectAsync(VoucherKind.Sale, sale2.Data.Id, new RejectVoucherRequest { Reason = "Sai thông tin khách hàng" });
        Assert.True(okReject.Succeeded);
        Assert.Equal(4m, (await ctx.Db.Products.AsNoTracking().SingleAsync(p => p.Id == ringProduct.Id)).CurrentStock);

        // Nhật ký duyệt ghi nhận đầy đủ
        var logs = await ctx.ApprovalService.GetLogsAsync(VoucherKind.Sale, sale2.Data.Id);
        Assert.True(logs.Count >= 2);
    }

    [Fact]
    public async Task ReportsAndStockAsOfDate_CountOnlyValidVouchers_AndSupportMonthSwitching()
    {
        await using var ctx = await SalesInventoryTestContext.CreateAsync(seedDemo: true);

        // NV Bán hàng không được xem báo cáo
        ctx.CurrentUser.UseSalesStaff();
        var forbiddenRep = await ctx.ReportService.GetMonthlySalesRevenueReportAsync("2026-12");
        Assert.False(forbiddenRep.Succeeded);
        Assert.Equal(ServiceErrorCode.Forbidden, forbiddenRep.ErrorCode);

        // Quản lý xem báo cáo tháng 11/2026 và tháng 12/2026
        ctx.CurrentUser.UseManager();

        var novRevenue = await ctx.ReportService.GetMonthlySalesRevenueReportAsync("2026-11");
        Assert.True(novRevenue.Succeeded);
        Assert.Equal(1, novRevenue.Data!.ApprovedReceiptCount);
        Assert.True(novRevenue.Data.TotalApprovedRevenue > 0m);

        // Tháng 12/2026 có 1 phiếu bán Đã duyệt (PB0002) và 1 phiếu Chờ duyệt (PB0003) -> chỉ đếm PB0002 vào doanh thu!
        var decRevenue = await ctx.ReportService.GetMonthlySalesRevenueReportAsync("2026-12");
        Assert.True(decRevenue.Succeeded);
        Assert.Equal(1, decRevenue.Data!.ApprovedReceiptCount);
        var pendingBreakdown = decRevenue.Data.StatusBreakdown.Single(b => b.Status == VoucherStatus.PendingApproval);
        Assert.Equal(1, pendingBreakdown.ReceiptCount);
        Assert.False(pendingBreakdown.IncludedInRevenue);

        // Báo cáo tồn kho tháng 11/2026 cho SP001: tồn đầu 14, mua 5 (15/11), bán 2.5 (20/11) -> tồn cuối 16.5
        var novInv = await ctx.ReportService.GetMonthlyInventoryReportAsync("2026-11");
        Assert.True(novInv.Succeeded);
        var sp001Nov = novInv.Data!.Rows.Single(r => r.ProductCode == "SP001");
        Assert.Equal(14m, sp001Nov.OpeningQuantity);
        Assert.Equal(5m, sp001Nov.PurchasedQuantity);
        Assert.Equal(2.5m, sp001Nov.SoldQuantity);
        Assert.Equal(16.5m, sp001Nov.ClosingQuantity);

        // Báo cáo tồn kho tháng 12/2026 cho SP001: tồn đầu 16.5, mua 0, bán 1 (PB0003 Chờ duyệt) -> tồn cuối 15.5
        var decInv = await ctx.ReportService.GetMonthlyInventoryReportAsync("2026-12");
        Assert.True(decInv.Succeeded);
        var sp001Dec = decInv.Data!.Rows.Single(r => r.ProductCode == "SP001");
        Assert.Equal(16.5m, sp001Dec.OpeningQuantity);
        Assert.Equal(0m, sp001Dec.PurchasedQuantity);
        Assert.Equal(1m, sp001Dec.SoldQuantity);
        Assert.Equal(15.5m, sp001Dec.ClosingQuantity);

        // Tồn kho theo mốc ngày 2026-11-18 (sau mua 15/11, trước bán 20/11): 14 + 5 = 19
        var sp001Entity = await ctx.Db.Products.AsNoTracking().SingleAsync(p => p.Code == "SP001");
        var stockOnNov18 = await ctx.InventoryService.GetStockAsOfDateAsync(new DateOnly(2026, 11, 18), sp001Entity.Id);
        Assert.Single(stockOnNov18);
        Assert.Equal(19m, stockOnNov18[0].StockQuantity);

        // Báo cáo mua hàng tháng 12/2026: 1 phiếu đã duyệt (PM0002), 1 phiếu chờ duyệt (PM0003)
        var decPurchase = await ctx.ReportService.GetMonthlyPurchaseReportAsync("2026-12");
        Assert.True(decPurchase.Succeeded);
        Assert.Equal(1, decPurchase.Data!.ApprovedReceiptCount);
        Assert.Equal(1, decPurchase.Data.PendingReceiptCount);
    }
}
