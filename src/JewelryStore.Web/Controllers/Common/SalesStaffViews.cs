using System.Security.Claims;
using JewelryStore.Web.Models.DTOs.Catalog;
using JewelryStore.Web.Models.DTOs.Inventory;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Services.Auth;

namespace JewelryStore.Web.Controllers.Common;

// Tài khoản không có quyền xem giá mua (mặc định: nhân viên bán hàng) không thấy giá mua, tỷ lệ lợi nhuận và tiền trên phiếu mua.
// Dữ liệu được bỏ ở máy chủ, không chỉ ẩn trên giao diện.
public static class SalesStaffViews
{
    public static bool HidesCost(this ClaimsPrincipal user) => !user.HasRight(StoreRights.ViewCost);

    public static object WithoutCost(ProductDto p) => new
    {
        p.Id, p.Code, p.Name, p.ProductTypeId, p.ProductTypeName, p.UnitName, p.AllowDecimal,
        p.SellingPrice, p.CurrentStock, p.IsActive, p.HasTransactions
    };

    public static object WithoutCost(ProductTypeDto t) => new
    {
        t.Id, t.Code, t.Name, t.UnitId, t.UnitName, t.AllowDecimal, t.IsInUse
    };

    public static object WithoutCost(ProductStockDto p) => new
    {
        p.ProductCode, p.ProductName, p.ProductTypeCode, p.ProductTypeName, p.UnitName, p.AllowDecimal,
        p.SellingPrice, p.CurrentStock, p.IsActive
    };

    public static object WithoutCost(PurchaseReceiptDto p) => new
    {
        p.VoucherCode, p.ReceiptDate, p.Status, p.SupplierId, p.SupplierName, p.SupplierPhone,
        p.CreatedBy, p.CreatedByName, p.ProcessedBy, p.ProcessedAt, p.RejectReason,
        Lines = p.Lines.Select(l => new { l.LineNumber, l.ProductId, l.ProductName, l.UnitName, l.AllowDecimal, l.Quantity }).ToArray()
    };
}
