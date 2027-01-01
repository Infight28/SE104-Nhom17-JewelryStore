using System.Data;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Catalog;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Catalog;

public interface IProductService
{
    Task<IReadOnlyList<ProductDto>> SearchAsync(ProductFilterRequest? filter = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<ProductDto>> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task<bool> IsPurchasePriceLockedAsync(string id, CancellationToken cancellationToken = default);
    Task<ServiceResult<ProductDto>> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<ProductDto>> UpdateAsync(string id, UpdateProductRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(string id, CancellationToken cancellationToken = default);
}

public sealed class ProductService : IProductService
{
    private const string DuplicateNameMessage = "Tên sản phẩm đã tồn tại.";
    private readonly ApplicationDbContext _db;
    private readonly ICurrentUserAccessor _currentUser;

    public ProductService(ApplicationDbContext db, ICurrentUserAccessor currentUser, IClock clock)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<ProductDto>> SearchAsync(ProductFilterRequest? filter = null, CancellationToken cancellationToken = default)
    {
        var query = _db.SanPhams.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter?.ProductTypeId))
        {
            var typeId = filter.ProductTypeId.Trim();
            query = query.Where(x => x.MaLoaiSP == typeId);
        }
        if (filter?.IsActive is bool isActive)
        {
            var status = isActive ? "Đang kinh doanh" : "Ngừng kinh doanh";
            query = query.Where(x => x.TinhTrang == status);
        }
        if (!string.IsNullOrWhiteSpace(filter?.Keyword))
        {
            var keyword = filter.Keyword.Trim().ToLower();
            query = query.Where(x => x.MaSP.ToLower().Contains(keyword) || x.TenSP.ToLower().Contains(keyword));
        }

        var products = await query.Include(x => x.LoaiSanPham).ThenInclude(x => x.DonViTinh)
            .OrderBy(x => x.MaSP).ToListAsync(cancellationToken);
        var productIds = products.Select(x => x.MaSP).ToList();
        var referencedIds = await _db.CtPhieuMuaHangs.Where(x => productIds.Contains(x.MaSP)).Select(x => x.MaSP)
            .Concat(_db.CtPhieuBanHangs.Where(x => productIds.Contains(x.MaSP)).Select(x => x.MaSP))
            .Concat(_db.CtPhieuKiemKes.Where(x => productIds.Contains(x.MaSP)).Select(x => x.MaSP))
            .Concat(_db.BaoCaoTonKhoThangs.Where(x => productIds.Contains(x.MaSP)).Select(x => x.MaSP))
            .Distinct().ToListAsync(cancellationToken);
        var used = referencedIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return products.Select(x => Map(x, used.Contains(x.MaSP))).ToList();
    }

    public async Task<ServiceResult<ProductDto>> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.SanPhams.AsNoTracking().Include(x => x.LoaiSanPham).ThenInclude(x => x.DonViTinh)
            .FirstOrDefaultAsync(x => x.MaSP == id.Trim(), cancellationToken);
        if (entity is null)
            return ServiceResult<ProductDto>.NotFound("Không tìm thấy sản phẩm.");

        var hasReferences = await HasReferencesAsync(entity.MaSP, cancellationToken);
        return ServiceResult<ProductDto>.Ok(Map(entity, hasReferences));
    }

    public async Task<bool> IsPurchasePriceLockedAsync(string id, CancellationToken cancellationToken = default)
    {
        var normalizedId = id.Trim();
        var product = await _db.SanPhams.AsNoTracking()
            .Where(x => x.MaSP == normalizedId)
            .Select(x => new { x.MaSP, x.SoLuongTon })
            .FirstOrDefaultAsync(cancellationToken);
        return product is not null
            && await CatalogGuards.HasPurchasePriceLockAsync(_db, product.MaSP, product.SoLuongTon, cancellationToken);
    }

    public async Task<ServiceResult<ProductDto>> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        var authorization = await CatalogGuards.AuthorizeWriteAsync(_db, _currentUser.GetCurrentUser(), cancellationToken);
        if (!authorization.Succeeded)
            return ServiceResult<ProductDto>.Fail(authorization.ErrorCode, authorization.Errors.ToArray());
        var validation = Validate(request);
        if (!validation.Succeeded)
            return ServiceResult<ProductDto>.Fail(validation.ErrorCode, validation.Errors.ToArray());

        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var createLock = await CatalogGuards.AcquireCreateLockAsync(_db, "Catalog:Create:SANPHAM", cancellationToken);
            if (!createLock.Succeeded)
                return ServiceResult<ProductDto>.Fail(createLock.ErrorCode, createLock.Errors.ToArray());

            var name = request.Name.Trim();
            if (await _db.SanPhams.AnyAsync(x => x.TenSP.ToLower() == name.ToLower(), cancellationToken))
                return ServiceResult<ProductDto>.Conflict(DuplicateNameMessage);

            var type = await _db.LoaiSanPhams.Include(x => x.DonViTinh)
                .FirstOrDefaultAsync(x => x.MaLoaiSP == request.ProductTypeId.Trim(), cancellationToken);
            if (type is null)
                return ServiceResult<ProductDto>.Validation("Loại sản phẩm không tồn tại.");

            var price = ValidationHelpers.RoundMoney(request.PurchasePrice);
            if (!ValidationHelpers.TryCalculateSellingPrice(price, type.PhanTramLoiNhuan, out _))
                return ServiceResult<ProductDto>.Validation("Giá bán tính từ giá mua và tỷ lệ lợi nhuận vượt giới hạn lưu trữ cho phép.");

            var codes = await _db.SanPhams.Select(x => x.MaSP).ToListAsync(cancellationToken);
            var entity = new SanPham
            {
                MaSP = ValidationHelpers.GenerateNextCode("SP", codes, 3),
                TenSP = name,
                MaLoaiSP = type.MaLoaiSP,
                LoaiSanPham = type,
                DonGiaMua = price,
                SoLuongTon = 0m,
                TinhTrang = request.IsActive ? "Đang kinh doanh" : "Ngừng kinh doanh"
            };
            _db.SanPhams.Add(entity);
            var saved = await CatalogGuards.SaveAsync(_db, cancellationToken);
            if (!saved.Succeeded)
                return ServiceResult<ProductDto>.Fail(saved.ErrorCode, saved.Errors.ToArray());

            await transaction.CommitAsync(cancellationToken);
            return ServiceResult<ProductDto>.Ok(Map(entity, false), "Thêm sản phẩm thành công.");
        }
        catch (Exception exception) when (DatabaseWriteConflicts.IsWriteConflict(exception))
        {
            _db.ChangeTracker.Clear();
            return CatalogGuards.WriteConflict<ProductDto>();
        }
    }

    public async Task<ServiceResult<ProductDto>> UpdateAsync(string id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var authorization = await CatalogGuards.AuthorizeWriteAsync(_db, _currentUser.GetCurrentUser(), cancellationToken);
        if (!authorization.Succeeded)
            return ServiceResult<ProductDto>.Fail(authorization.ErrorCode, authorization.Errors.ToArray());
        var validation = Validate(request);
        if (!validation.Succeeded)
            return ServiceResult<ProductDto>.Fail(validation.ErrorCode, validation.Errors.ToArray());

        try
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var nameLock = await CatalogGuards.AcquireCreateLockAsync(_db, "Catalog:Create:SANPHAM", cancellationToken);
            if (!nameLock.Succeeded)
                return ServiceResult<ProductDto>.Fail(nameLock.ErrorCode, nameLock.Errors.ToArray());
            var entity = await _db.SanPhams.Include(x => x.LoaiSanPham).ThenInclude(x => x.DonViTinh)
                .FirstOrDefaultAsync(x => x.MaSP == id.Trim(), cancellationToken);
            if (entity is null)
                return ServiceResult<ProductDto>.NotFound("Không tìm thấy sản phẩm.");

            // Dữ liệu cũ có thể đã trùng tên: chỉ chặn khi đổi tên để vẫn sửa được các thông tin khác.
            var name = request.Name.Trim();
            if (CatalogGuards.IsRenamed(entity.TenSP, name)
                && await _db.SanPhams.AnyAsync(x => x.MaSP != entity.MaSP && x.TenSP.ToLower() == name.ToLower(), cancellationToken))
                return ServiceResult<ProductDto>.Conflict(DuplicateNameMessage);

            var type = await _db.LoaiSanPhams.Include(x => x.DonViTinh)
                .FirstOrDefaultAsync(x => x.MaLoaiSP == request.ProductTypeId.Trim(), cancellationToken);
            if (type is null)
                return ServiceResult<ProductDto>.Validation("Loại sản phẩm không tồn tại.");

            var hasReferences = await HasReferencesAsync(entity.MaSP, cancellationToken);
            if (type.MaDVT != entity.LoaiSanPham.MaDVT
                && (entity.SoLuongTon != 0m
                    || await CatalogGuards.HasUnitRuleReferencesAsync(
                        _db, _db.SanPhams.Where(x => x.MaSP == entity.MaSP).Select(x => x.MaSP), cancellationToken)))
                return ServiceResult<ProductDto>.Conflict("Sản phẩm đã có tồn hoặc được dùng trong chứng từ, báo cáo nên không được đổi đơn vị tính.");

            var price = ValidationHelpers.RoundMoney(request.PurchasePrice);
            if (price != entity.DonGiaMua
                && await CatalogGuards.HasPurchasePriceLockAsync(_db, entity.MaSP, entity.SoLuongTon, cancellationToken))
                return ServiceResult<ProductDto>.Conflict("Giá mua hiện hành của sản phẩm đã giao dịch được cập nhật qua phiếu mua hợp lệ.");
            if (!ValidationHelpers.TryCalculateSellingPrice(price, type.PhanTramLoiNhuan, out _))
                return ServiceResult<ProductDto>.Validation("Giá bán tính từ giá mua và tỷ lệ lợi nhuận vượt giới hạn lưu trữ cho phép.");

            entity.TenSP = name;
            entity.MaLoaiSP = type.MaLoaiSP;
            entity.LoaiSanPham = type;
            entity.DonGiaMua = price;
            entity.TinhTrang = request.IsActive ? "Đang kinh doanh" : "Ngừng kinh doanh";
            var saved = await CatalogGuards.SaveAsync(_db, cancellationToken);
            if (!saved.Succeeded)
                return ServiceResult<ProductDto>.Fail(saved.ErrorCode, saved.Errors.ToArray());
            await transaction.CommitAsync(cancellationToken);
            return ServiceResult<ProductDto>.Ok(Map(entity, hasReferences), "Cập nhật sản phẩm thành công.");
        }
        catch (Exception exception) when (DatabaseWriteConflicts.IsWriteConflict(exception))
        {
            _db.ChangeTracker.Clear();
            return CatalogGuards.WriteConflict<ProductDto>();
        }
    }

    public async Task<ServiceResult> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var authorization = await CatalogGuards.AuthorizeWriteAsync(_db, _currentUser.GetCurrentUser(), cancellationToken);
        if (!authorization.Succeeded)
            return authorization;

        var entity = await _db.SanPhams.FirstOrDefaultAsync(x => x.MaSP == id.Trim(), cancellationToken);
        if (entity is null)
            return ServiceResult.NotFound("Không tìm thấy sản phẩm.");
        if (entity.SoLuongTon != 0m || await HasReferencesAsync(entity.MaSP, cancellationToken))
            return ServiceResult.Conflict("Sản phẩm còn tồn hoặc đã được dùng trong chứng từ, báo cáo nên không thể xóa; hãy chuyển sang Ngừng kinh doanh.");

        _db.SanPhams.Remove(entity);
        var saved = await CatalogGuards.SaveAsync(_db, cancellationToken);
        return saved.Succeeded ? ServiceResult.Ok("Đã xóa sản phẩm.") : saved;
    }

    private Task<bool> HasReferencesAsync(string id, CancellationToken cancellationToken) =>
        CatalogGuards.HasProductReferencesAsync(_db, _db.SanPhams.Where(x => x.MaSP == id).Select(x => x.MaSP), cancellationToken);

    private static ServiceResult Validate(CreateProductRequest request)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length is 0 or > 150)
            return ServiceResult.Validation("Tên sản phẩm phải có từ 1 đến 150 ký tự.");
        if (string.IsNullOrWhiteSpace(request.ProductTypeId) || request.ProductTypeId.Trim().Length > 20)
            return ServiceResult.Validation("Mã loại sản phẩm không hợp lệ.");
        if (!CatalogGuards.IsMoneyInRange(request.PurchasePrice)
            || ValidationHelpers.RoundMoney(request.PurchasePrice) != request.PurchasePrice)
            return ServiceResult.Validation("Giá mua sản phẩm phải không âm, tối đa 2 chữ số thập phân và không vượt mức lưu trữ cho phép.");
        return ServiceResult.Ok();
    }

    private static ProductDto Map(SanPham entity, bool hasReferences) => new(
        entity.MaSP, entity.MaSP, entity.TenSP, entity.MaLoaiSP,
        entity.LoaiSanPham.TenLoaiSP, entity.LoaiSanPham.DonViTinh.TenDVT,
        entity.LoaiSanPham.DonViTinh.ChoPhepSoLe, entity.LoaiSanPham.PhanTramLoiNhuan,
        entity.DonGiaMua,
        ValidationHelpers.CalculateSellingPrice(entity.DonGiaMua, entity.LoaiSanPham.PhanTramLoiNhuan),
        entity.SoLuongTon, entity.TinhTrang == "Đang kinh doanh", hasReferences);
}
