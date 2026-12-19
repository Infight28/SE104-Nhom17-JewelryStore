using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Transactions;

public class PurchaseAndSaleServiceTests
{
    [Fact]
    public async Task Purchase_DraftSubmitEditCancel_UpdatesStockAccordingToStatus()
    {
        await using var ctx = await SalesInventoryTestContext.CreateAsync();
        var (_, _, _, _, goldProduct, _, supplier, _) = await ctx.SeedMinimalAsync();
        ctx.CurrentUser.UseWarehouseStaff();

        // 1. Lưu Nháp -> KHÔNG tăng tồn kho
        var draftRes = await ctx.PurchaseService.CreateAsync(new CreatePurchaseReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            SupplierId = supplier.Id,
            SubmitForApproval = false,
            Lines = [new PurchaseReceiptLineRequest { ProductId = goldProduct.Id, Quantity = 2.5m, UnitPrice = 8_200_000m }]
        });
        Assert.True(draftRes.Succeeded);
        Assert.Equal(VoucherStatus.Draft, draftRes.Data!.Status);

        var stockAfterDraft = (await ctx.Db.Products.AsNoTracking().SingleAsync(p => p.Id == goldProduct.Id)).CurrentStock;
        Assert.Equal(10m, stockAfterDraft);

        // 2. Gửi duyệt (Draft -> PendingApproval) -> tăng tồn 10 + 2.5 = 12.5 và cập nhật giá mua mới
        var submitRes = await ctx.PurchaseService.SubmitForApprovalAsync(draftRes.Data.Id);
        Assert.True(submitRes.Succeeded);
        Assert.Equal(VoucherStatus.PendingApproval, submitRes.Data!.Status);

        var prodAfterSubmit = await ctx.Db.Products.AsNoTracking().SingleAsync(p => p.Id == goldProduct.Id);
        Assert.Equal(12.5m, prodAfterSubmit.CurrentStock);
        Assert.Equal(8_200_000m, prodAfterSubmit.PurchasePrice);

        // 3. Sửa phiếu mua Chờ duyệt từ 2.5 -> 4.0 chỉ -> tồn thành 14.0
        var editRes = await ctx.PurchaseService.UpdateAsync(draftRes.Data.Id, new UpdatePurchaseReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            SupplierId = supplier.Id,
            Lines = [new PurchaseReceiptLineRequest { ProductId = goldProduct.Id, Quantity = 4m, UnitPrice = 8_300_000m }]
        });
        Assert.True(editRes.Succeeded);
        Assert.Equal(14m, (await ctx.Db.Products.AsNoTracking().SingleAsync(p => p.Id == goldProduct.Id)).CurrentStock);

        // 4. Hủy phiếu mua Chờ duyệt -> hoàn tồn về đúng 10.0
        var cancelRes = await ctx.PurchaseService.CancelAsync(draftRes.Data.Id, new CancelVoucherRequest { Reason = "Nhập nhầm lô hàng" });
        Assert.True(cancelRes.Succeeded);
        Assert.Equal(VoucherStatus.Cancelled, cancelRes.Data!.Status);
        Assert.Equal(10m, (await ctx.Db.Products.AsNoTracking().SingleAsync(p => p.Id == goldProduct.Id)).CurrentStock);
    }

    [Fact]
    public async Task Purchase_EditCancelReject_BlockedWhenResultingStockWouldBeNegative()
    {
        await using var ctx = await SalesInventoryTestContext.CreateAsync();
        var (_, _, _, _, _, ringProduct, supplier, customer) = await ctx.SeedMinimalAsync();

        // Tồn đầu của ringProduct = 5. Nhập thêm 5 -> tồn = 10.
        ctx.CurrentUser.UseWarehouseStaff();
        var purchaseRes = await ctx.PurchaseService.CreateAsync(new CreatePurchaseReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            SupplierId = supplier.Id,
            SubmitForApproval = true,
            Lines = [new PurchaseReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 5m, UnitPrice = 5_000_000m }]
        });
        Assert.True(purchaseRes.Succeeded);
        Assert.Equal(10m, (await ctx.Db.Products.AsNoTracking().SingleAsync(p => p.Id == ringProduct.Id)).CurrentStock);

        // Bán ra 8 chiếc -> tồn còn 2 chiếc.
        ctx.CurrentUser.UseSalesStaff();
        var saleRes = await ctx.SaleService.CreateAsync(new CreateSaleReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            CustomerId = customer.Id,
            PaymentMethod = PaymentMethod.Cash,
            ReceivedAmount = 48_000_000m,
            Lines = [new SaleReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 8m }]
        });
        Assert.True(saleRes.Succeeded);
        Assert.Equal(2m, (await ctx.Db.Products.AsNoTracking().SingleAsync(p => p.Id == ringProduct.Id)).CurrentStock);

        // NV Kho sửa phiếu mua giảm từ 5 xuống 2 (delta = -3 -> tồn sẽ thành -1) -> PHẢI CHẶN
        ctx.CurrentUser.UseWarehouseStaff();
        var badEdit = await ctx.PurchaseService.UpdateAsync(purchaseRes.Data!.Id, new UpdatePurchaseReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            SupplierId = supplier.Id,
            Lines = [new PurchaseReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 2m, UnitPrice = 5_000_000m }]
        });
        Assert.False(badEdit.Succeeded);
        Assert.Equal(ServiceErrorCode.ValidationError, badEdit.ErrorCode);
        Assert.Equal(2m, (await ctx.Db.Products.AsNoTracking().SingleAsync(p => p.Id == ringProduct.Id)).CurrentStock);

        // NV Kho hủy phiếu mua (-5 -> tồn sẽ thành -3) -> PHẢI CHẶN
        var badCancel = await ctx.PurchaseService.CancelAsync(purchaseRes.Data.Id, new CancelVoucherRequest { Reason = "Thử hủy phiếu đã bán" });
        Assert.False(badCancel.Succeeded);
        Assert.Equal(ServiceErrorCode.ValidationError, badCancel.ErrorCode);

        // Quản lý từ chối phiếu mua (-5 -> tồn sẽ thành -3) -> PHẢI CHẶN
        ctx.CurrentUser.UseManager();
        var badReject = await ctx.PurchaseService.RejectAsync(purchaseRes.Data.Id, new RejectVoucherRequest { Reason = "Thử từ chối lô đã bán" });
        Assert.False(badReject.Succeeded);
        Assert.Equal(ServiceErrorCode.ValidationError, badReject.ErrorCode);
        Assert.Equal(2m, (await ctx.Db.Products.AsNoTracking().SingleAsync(p => p.Id == ringProduct.Id)).CurrentStock);
    }

    [Fact]
    public async Task Sale_Validations_PreventOverselling_InvalidUnit_WrongPayment_AndRoleViolations()
    {
        await using var ctx = await SalesInventoryTestContext.CreateAsync();
        var (_, _, _, _, _, ringProduct, _, customer) = await ctx.SeedMinimalAsync();

        // 1. Quản lý KHÔNG được lập phiếu bán
        ctx.CurrentUser.UseManager();
        var mgrSale = await ctx.SaleService.CreateAsync(new CreateSaleReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            CustomerId = customer.Id,
            PaymentMethod = PaymentMethod.Cash,
            ReceivedAmount = 6_000_000m,
            Lines = [new SaleReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 1m }]
        });
        Assert.False(mgrSale.Succeeded);
        Assert.Equal(ServiceErrorCode.Forbidden, mgrSale.ErrorCode);

        // 2. NV Kho KHÔNG được lập phiếu bán
        ctx.CurrentUser.UseWarehouseStaff();
        var khoSale = await ctx.SaleService.CreateAsync(new CreateSaleReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            CustomerId = customer.Id,
            PaymentMethod = PaymentMethod.Cash,
            ReceivedAmount = 6_000_000m,
            Lines = [new SaleReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 1m }]
        });
        Assert.False(khoSale.Succeeded);
        Assert.Equal(ServiceErrorCode.Forbidden, khoSale.ErrorCode);

        ctx.CurrentUser.UseSalesStaff();

        // 3. Bán số lượng lẻ 0.5 Chiếc -> CHẶN
        var fracSale = await ctx.SaleService.CreateAsync(new CreateSaleReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            PaymentMethod = PaymentMethod.Cash,
            ReceivedAmount = 3_000_000m,
            Lines = [new SaleReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 0.5m }]
        });
        Assert.False(fracSale.Succeeded);
        Assert.Equal(ServiceErrorCode.ValidationError, fracSale.ErrorCode);

        // 4. Bán vượt tồn (6 > 5) -> CHẶN và tồn giữ nguyên 5
        var overSale = await ctx.SaleService.CreateAsync(new CreateSaleReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            PaymentMethod = PaymentMethod.Cash,
            ReceivedAmount = 36_000_000m,
            Lines = [new SaleReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 6m }]
        });
        Assert.False(overSale.Succeeded);
        Assert.Equal(ServiceErrorCode.ValidationError, overSale.ErrorCode);
        Assert.Equal(5m, (await ctx.Db.Products.AsNoTracking().SingleAsync(p => p.Id == ringProduct.Id)).CurrentStock);

        // 5. Tiền khách đưa < tổng tiền -> CHẶN
        var underPaid = await ctx.SaleService.CreateAsync(new CreateSaleReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            PaymentMethod = PaymentMethod.Cash,
            ReceivedAmount = 5_000_000m,
            Lines = [new SaleReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 1m }]
        });
        Assert.False(underPaid.Succeeded);
        Assert.Equal(ServiceErrorCode.ValidationError, underPaid.ErrorCode);

        // 6. Chuyển khoản nhưng ReceivedAmount != TotalAmount -> CHẶN
        var wrongBank = await ctx.SaleService.CreateAsync(new CreateSaleReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            PaymentMethod = PaymentMethod.BankTransfer,
            ReceivedAmount = 7_000_000m,
            Lines = [new SaleReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 1m }]
        });
        Assert.False(wrongBank.Succeeded);
        Assert.Equal(ServiceErrorCode.ValidationError, wrongBank.ErrorCode);

        // 7. Bán hợp lệ (tiền mặt trả dư -> tính đúng tiền thừa, trừ tồn kho, tự tạo khách hàng từ SĐT)
        var okSale = await ctx.SaleService.CreateAsync(new CreateSaleReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            CustomerName = "Khách mới SĐT",
            CustomerPhone = "0933 444 555",
            PaymentMethod = PaymentMethod.Cash,
            ReceivedAmount = 13_000_000m,
            Lines = [new SaleReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 2m }]
        });
        Assert.True(okSale.Succeeded);
        Assert.Equal(12_000_000m, okSale.Data!.TotalAmount);
        Assert.Equal(1_000_000m, okSale.Data.ChangeAmount);
        Assert.NotNull(okSale.Data.CustomerId);
        Assert.Equal(3m, (await ctx.Db.Products.AsNoTracking().SingleAsync(p => p.Id == ringProduct.Id)).CurrentStock);

        // 8. Sửa phiếu bán tăng từ 2 lên 5 (tồn còn 0) -> HỢP LỆ
        var editSaleOk = await ctx.SaleService.UpdateAsync(okSale.Data.Id, new UpdateSaleReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            CustomerId = okSale.Data.CustomerId,
            PaymentMethod = PaymentMethod.BankTransfer,
            ReceivedAmount = 30_000_000m,
            Lines = [new SaleReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 5m }]
        });
        Assert.True(editSaleOk.Succeeded);
        Assert.Equal(0m, (await ctx.Db.Products.AsNoTracking().SingleAsync(p => p.Id == ringProduct.Id)).CurrentStock);

        // 9. Hủy phiếu bán -> hoàn tồn đủ 5 chiếc
        var cancelSale = await ctx.SaleService.CancelAsync(okSale.Data.Id, new CancelVoucherRequest { Reason = "Khách đổi ý không mua" });
        Assert.True(cancelSale.Succeeded);
        Assert.Equal(5m, (await ctx.Db.Products.AsNoTracking().SingleAsync(p => p.Id == ringProduct.Id)).CurrentStock);
    }

    [Fact]
    public async Task LockedAccountingPeriod_BlocksPurchaseAndSaleCreation()
    {
        await using var ctx = await SalesInventoryTestContext.CreateAsync();
        var (_, _, _, _, _, ringProduct, supplier, _) = await ctx.SeedMinimalAsync();

        // Khóa kỳ tháng 11/2026
        ctx.Db.AccountingPeriods.Add(new AccountingPeriod
        {
            YearMonth = "2026-11",
            Status = AccountingPeriodStatus.Locked,
            UpdatedBy = "NV001"
        });
        await ctx.Db.SaveChangesAsync();

        ctx.CurrentUser.UseWarehouseStaff();
        var lockedPurchase = await ctx.PurchaseService.CreateAsync(new CreatePurchaseReceiptRequest
        {
            ReceiptDate = new DateOnly(2026, 11, 25),
            SupplierId = supplier.Id,
            Lines = [new PurchaseReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 1m, UnitPrice = 5_000_000m }]
        });
        Assert.False(lockedPurchase.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, lockedPurchase.ErrorCode);

        ctx.CurrentUser.UseSalesStaff();
        var lockedSale = await ctx.SaleService.CreateAsync(new CreateSaleReceiptRequest
        {
            ReceiptDate = new DateOnly(2026, 11, 25),
            PaymentMethod = PaymentMethod.Cash,
            ReceivedAmount = 6_000_000m,
            Lines = [new SaleReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 1m }]
        });
        Assert.False(lockedSale.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, lockedSale.ErrorCode);
    }
}
