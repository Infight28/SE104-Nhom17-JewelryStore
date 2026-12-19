using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Catalog;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Enums;
using Xunit;

namespace JewelryStore.Tests.Catalog;

public class CatalogServicesTests
{
    [Fact]
    public async Task Unit_CreateUpdateDelete_ValidAndReferencedCases()
    {
        await using var ctx = await SalesInventoryTestContext.CreateAsync();
        ctx.CurrentUser.UseManager();

        // Tạo hợp lệ
        var createRes = await ctx.UnitService.CreateAsync(new CreateUnitRequest { Name = "Carat", AllowDecimal = true });
        Assert.True(createRes.Succeeded);
        Assert.Equal("DVT01", createRes.Data!.Code);
        Assert.True(createRes.Data.AllowDecimal);

        // Chặn trùng tên (không phân biệt hoa thường)
        var dupRes = await ctx.UnitService.CreateAsync(new CreateUnitRequest { Name = "carat", AllowDecimal = false });
        Assert.False(dupRes.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, dupRes.ErrorCode);

        // Gắn với Loại SP -> không cho xóa vật lý
        var ptRes = await ctx.ProductTypeService.CreateAsync(new CreateProductTypeRequest
        {
            Name = "Đá quý",
            UnitId = createRes.Data.Id,
            ProfitMarginPercent = 25m
        });
        Assert.True(ptRes.Succeeded);

        var delReferenced = await ctx.UnitService.DeleteAsync(createRes.Data.Id);
        Assert.False(delReferenced.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, delReferenced.ErrorCode);

        // Nhân viên bán hàng không được tạo ĐVT
        ctx.CurrentUser.UseSalesStaff();
        var forbiddenRes = await ctx.UnitService.CreateAsync(new CreateUnitRequest { Name = "Bộ", AllowDecimal = false });
        Assert.False(forbiddenRes.Succeeded);
        Assert.Equal(ServiceErrorCode.Forbidden, forbiddenRes.ErrorCode);
    }

    [Fact]
    public async Task ProductType_CannotChangeUnitOrDelete_WhenProductExists()
    {
        await using var ctx = await SalesInventoryTestContext.CreateAsync();
        var (decUnit, _, _, ringType, _, _, _, _) = await ctx.SeedMinimalAsync();
        ctx.CurrentUser.UseManager();

        // Chặn đổi ĐVT của Loại SP đã có sản phẩm
        var changeUnit = await ctx.ProductTypeService.UpdateAsync(ringType.Id, new UpdateProductTypeRequest
        {
            Name = ringType.Name,
            UnitId = decUnit.Id,
            ProfitMarginPercent = 18m,
            IsActive = true
        });
        Assert.False(changeUnit.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, changeUnit.ErrorCode);

        // Chặn xóa Loại SP đã có sản phẩm
        var delRes = await ctx.ProductTypeService.DeleteAsync(ringType.Id);
        Assert.False(delRes.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, delRes.ErrorCode);

        // Cho phép sửa % lợi nhuận khi giữ nguyên UnitId
        var okUpdate = await ctx.ProductTypeService.UpdateAsync(ringType.Id, new UpdateProductTypeRequest
        {
            Name = "Nhẫn cao cấp",
            UnitId = ringType.UnitId,
            ProfitMarginPercent = 25m,
            IsActive = true
        });
        Assert.True(okUpdate.Succeeded);
        Assert.Equal(25m, okUpdate.Data!.ProfitMarginPercent);
    }

    [Fact]
    public async Task Product_ValidatesPriceDecimalUnit_AndBlocksPhysicalDeleteAfterTransaction()
    {
        await using var ctx = await SalesInventoryTestContext.CreateAsync();
        var (_, _, _, ringType, _, ringProduct, _, customer) = await ctx.SeedMinimalAsync();
        ctx.CurrentUser.UseManager();

        // Giá mua <= 0 -> chặn
        var negPrice = await ctx.ProductService.CreateAsync(new CreateProductRequest
        {
            Name = "Nhẫn test âm giá",
            ProductTypeId = ringType.Id,
            PurchasePrice = -1000m,
            OpeningStock = 1m
        });
        Assert.False(negPrice.Succeeded);
        Assert.Equal(ServiceErrorCode.ValidationError, negPrice.ErrorCode);

        // Tồn đầu lẻ 0.5 Chiếc (đơn vị nguyên) -> chặn
        var fracOpening = await ctx.ProductService.CreateAsync(new CreateProductRequest
        {
            Name = "Nhẫn test lẻ tồn",
            ProductTypeId = ringType.Id,
            PurchasePrice = 2_000_000m,
            OpeningStock = 0.5m
        });
        Assert.False(fracOpening.Succeeded);
        Assert.Equal(ServiceErrorCode.ValidationError, fracOpening.ErrorCode);

        // Tạo sản phẩm mới hợp lệ & kiểm tra giá bán tự động (2_000_000 * 1.2 = 2_400_000)
        var created = await ctx.ProductService.CreateAsync(new CreateProductRequest
        {
            Name = "Nhẫn cưới trơn 18K",
            ProductTypeId = ringType.Id,
            PurchasePrice = 2_000_000m,
            OpeningStock = 3m
        });
        Assert.True(created.Succeeded);
        Assert.Equal(2_400_000m, created.Data!.SellingPrice);

        // Chưa có giao dịch -> xóa vật lý được
        var deleteUnused = await ctx.ProductService.DeleteAsync(created.Data.Id);
        Assert.True(deleteUnused.Succeeded);

        // Phát sinh phiếu bán trên ringProduct -> KHÔNG cho xóa vật lý
        ctx.CurrentUser.UseSalesStaff();
        var saleRes = await ctx.SaleService.CreateAsync(new CreateSaleReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            CustomerId = customer.Id,
            PaymentMethod = PaymentMethod.Cash,
            ReceivedAmount = 6_000_000m,
            Lines = [new SaleReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 1m }]
        });
        Assert.True(saleRes.Succeeded);

        ctx.CurrentUser.UseManager();
        var deleteUsed = await ctx.ProductService.DeleteAsync(ringProduct.Id);
        Assert.False(deleteUsed.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, deleteUsed.ErrorCode);
    }

    [Fact]
    public async Task SupplierAndCustomer_ValidateVietnamPhone_NormalizeSearch_AndHistory()
    {
        await using var ctx = await SalesInventoryTestContext.CreateAsync();
        var (_, _, _, _, _, ringProduct, supplier, _) = await ctx.SeedMinimalAsync();
        ctx.CurrentUser.UseManager();

        // SĐT nhà cung cấp sai -> chặn
        var badSup = await ctx.SupplierService.CreateAsync(new CreateSupplierRequest
        {
            Name = "NCC Lỗi SĐT",
            Phone = "12345"
        });
        Assert.False(badSup.Succeeded);
        Assert.Equal(ServiceErrorCode.ValidationError, badSup.ErrorCode);

        // SĐT +84 hợp lệ -> chuẩn hóa tìm được bằng 09...
        var okSup = await ctx.SupplierService.CreateAsync(new CreateSupplierRequest
        {
            Name = "Xưởng Kim Hoàn Phương Đông",
            Phone = "+84 909 555 666"
        });
        Assert.True(okSup.Succeeded);

        var foundSup = await ctx.SupplierService.SearchAsync(new SupplierFilterRequest { Keyword = "0909555666" });
        Assert.Single(foundSup);
        Assert.Equal(okSup.Data!.Id, foundSup[0].Id);

        // NCC đã có phiếu mua -> chặn xóa vật lý
        ctx.CurrentUser.UseWarehouseStaff();
        var pRes = await ctx.PurchaseService.CreateAsync(new CreatePurchaseReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            SupplierId = supplier.Id,
            Lines = [new PurchaseReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 2m, UnitPrice = 5_000_000m }]
        });
        Assert.True(pRes.Succeeded);

        ctx.CurrentUser.UseManager();
        var delSup = await ctx.SupplierService.DeleteAsync(supplier.Id);
        Assert.False(delSup.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, delSup.ErrorCode);

        // Tạo khách hàng mới + bán hàng + tra cứu lịch sử giao dịch
        ctx.CurrentUser.UseSalesStaff();
        var custRes = await ctx.CustomerService.CreateAsync(new CreateCustomerRequest
        {
            Name = "Lê Thị Mai",
            Phone = "0918 777 888"
        });
        Assert.True(custRes.Succeeded);

        var sRes = await ctx.SaleService.CreateAsync(new CreateSaleReceiptRequest
        {
            ReceiptDate = ctx.Clock.Today,
            CustomerId = custRes.Data!.Id,
            PaymentMethod = PaymentMethod.BankTransfer,
            ReceivedAmount = 6_000_000m,
            Lines = [new SaleReceiptLineRequest { ProductId = ringProduct.Id, Quantity = 1m }]
        });
        Assert.True(sRes.Succeeded);

        var historyRes = await ctx.CustomerService.GetHistoryAsync(custRes.Data.Id);
        Assert.True(historyRes.Succeeded);
        Assert.Single(historyRes.Data!.Sales);
        Assert.Equal(sRes.Data!.VoucherCode, historyRes.Data.Sales[0].VoucherCode);

        // Chặn xóa khách hàng đã có giao dịch
        ctx.CurrentUser.UseManager();
        var delCust = await ctx.CustomerService.DeleteAsync(custRes.Data.Id);
        Assert.False(delCust.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, delCust.ErrorCode);
    }
}
