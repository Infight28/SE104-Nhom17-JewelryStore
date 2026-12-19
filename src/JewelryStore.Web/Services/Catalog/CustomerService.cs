using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Catalog;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Catalog;

public interface ICustomerService
{
    Task<IReadOnlyList<CustomerDto>> SearchAsync(CustomerFilterRequest? filter = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<CustomerDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<CustomerHistoryDto>> GetHistoryAsync(int id, CancellationToken cancellationToken = default);
    Task<ServiceResult<CustomerDto>> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult<CustomerDto>> UpdateAsync(int id, UpdateCustomerRequest request, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public sealed class CustomerService : ICustomerService
{
    private readonly ISalesInventoryDbContext _db;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IClock _clock;

    public CustomerService(ISalesInventoryDbContext db, ICurrentUserAccessor currentUser, IClock clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<CustomerDto>> SearchAsync(CustomerFilterRequest? filter = null, CancellationToken cancellationToken = default)
    {
        var query = _db.Customers.AsNoTracking().Include(c => c.SaleReceipts).AsQueryable();

        if (filter is not null)
        {
            if (filter.IsActive.HasValue)
            {
                query = query.Where(c => c.IsActive == filter.IsActive.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.Keyword))
            {
                var kw = filter.Keyword.Trim().ToLower();
                var phoneDigits = ValidationHelpers.NormalizePhone(filter.Keyword);
                query = query.Where(c =>
                    c.Code.ToLower().Contains(kw) ||
                    c.Name.ToLower().Contains(kw) ||
                    (c.Phone != null && c.Phone.ToLower().Contains(kw)) ||
                    (!string.IsNullOrEmpty(phoneDigits) && c.NormalizedPhone != null && c.NormalizedPhone.Contains(phoneDigits)));
            }
        }

        var list = await query.OrderBy(c => c.Code).ToListAsync(cancellationToken);
        return list.Select(MapToDto).ToList();
    }

    public async Task<ServiceResult<CustomerDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.Customers
            .AsNoTracking()
            .Include(c => c.SaleReceipts)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        return entity is null
            ? ServiceResult<CustomerDto>.NotFound("Không tìm thấy khách hàng.")
            : ServiceResult<CustomerDto>.Ok(MapToDto(entity));
    }

    public async Task<ServiceResult<CustomerHistoryDto>> GetHistoryAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.Customers
            .AsNoTracking()
            .Include(c => c.SaleReceipts)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (entity is null)
        {
            return ServiceResult<CustomerHistoryDto>.NotFound("Không tìm thấy khách hàng.");
        }

        var sales = entity.SaleReceipts
            .OrderByDescending(r => r.ReceiptDate)
            .ThenByDescending(r => r.Id)
            .Select(r => new CustomerSaleHistoryItemDto(
                r.Id,
                r.VoucherCode,
                r.ReceiptDate,
                r.CreatedByName,
                r.TotalAmount,
                r.Status.ToString(),
                r.Status.ToVietnameseLabel()))
            .ToList();

        return ServiceResult<CustomerHistoryDto>.Ok(new CustomerHistoryDto(MapToDto(entity), sales));
    }

    public async Task<ServiceResult<CustomerDto>> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanManageCatalog && !actor.EffectiveCanCreateSale)
        {
            return ServiceResult<CustomerDto>.Forbidden("Bạn không có quyền thêm thông tin khách hàng.");
        }

        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(name))
        {
            return ServiceResult<CustomerDto>.Validation("Tên khách hàng là bắt buộc.");
        }

        if (!ValidationHelpers.IsValidVietnamPhone(request.Phone, required: false))
        {
            return ServiceResult<CustomerDto>.Validation("Số điện thoại khách hàng không hợp lệ (cần 10–11 chữ số Việt Nam, bắt đầu bằng 0 hoặc +84).");
        }

        var normalizedPhone = string.IsNullOrWhiteSpace(request.Phone)
            ? null
            : ValidationHelpers.NormalizePhone(request.Phone);

        if (normalizedPhone is not null && await _db.Customers.AnyAsync(c => c.NormalizedPhone == normalizedPhone, cancellationToken))
        {
            return ServiceResult<CustomerDto>.Conflict($"Đã tồn tại khách hàng sử dụng số điện thoại '{request.Phone!.Trim()}'.");
        }

        var existingCodes = await _db.Customers.Select(c => c.Code).ToListAsync(cancellationToken);
        var entity = new Customer
        {
            Code = ValidationHelpers.GenerateNextCode("KH", existingCodes, 4),
            Name = name,
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            NormalizedPhone = normalizedPhone,
            Address = request.Address?.Trim(),
            Notes = request.Notes?.Trim(),
            IsActive = request.IsActive,
            CreatedAt = _clock.UtcNow
        };

        _db.Customers.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return ServiceResult<CustomerDto>.Ok(MapToDto(entity), "Thêm khách hàng thành công.");
    }

    public async Task<ServiceResult<CustomerDto>> UpdateAsync(int id, UpdateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanManageCatalog && !actor.EffectiveCanCreateSale)
        {
            return ServiceResult<CustomerDto>.Forbidden("Bạn không có quyền cập nhật thông tin khách hàng.");
        }

        var entity = await _db.Customers.Include(c => c.SaleReceipts).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult<CustomerDto>.NotFound("Không tìm thấy khách hàng.");
        }

        var name = (request.Name ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(name))
        {
            return ServiceResult<CustomerDto>.Validation("Tên khách hàng là bắt buộc.");
        }

        if (!ValidationHelpers.IsValidVietnamPhone(request.Phone, required: false))
        {
            return ServiceResult<CustomerDto>.Validation("Số điện thoại khách hàng không hợp lệ (cần 10–11 chữ số Việt Nam, bắt đầu bằng 0 hoặc +84).");
        }

        var normalizedPhone = string.IsNullOrWhiteSpace(request.Phone)
            ? null
            : ValidationHelpers.NormalizePhone(request.Phone);

        if (normalizedPhone is not null && await _db.Customers.AnyAsync(c => c.Id != id && c.NormalizedPhone == normalizedPhone, cancellationToken))
        {
            return ServiceResult<CustomerDto>.Conflict($"Số điện thoại '{request.Phone!.Trim()}' đã thuộc về khách hàng khác.");
        }

        entity.Name = name;
        entity.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        entity.NormalizedPhone = normalizedPhone;
        entity.Address = request.Address?.Trim();
        entity.Notes = request.Notes?.Trim();
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = _clock.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<CustomerDto>.Ok(MapToDto(entity), "Cập nhật khách hàng thành công.");
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var actor = _currentUser.GetCurrentUser();
        if (!actor.EffectiveCanManageCatalog)
        {
            return ServiceResult.Forbidden("Chỉ Quản lý hoặc tài khoản được cấp quyền quản lý danh mục mới được xóa khách hàng.");
        }

        var entity = await _db.Customers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (entity is null)
        {
            return ServiceResult.NotFound("Không tìm thấy khách hàng.");
        }

        if (await _db.SaleReceipts.AnyAsync(r => r.CustomerId == id, cancellationToken))
        {
            return ServiceResult.Conflict($"Khách hàng '{entity.Code} - {entity.Name}' đã phát sinh giao dịch bán hàng nên không thể xóa vật lý.");
        }

        _db.Customers.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult.Ok("Đã xóa khách hàng.");
    }

    private static CustomerDto MapToDto(Customer c)
    {
        var validSales = c.SaleReceipts.Where(r => r.Status == VoucherStatus.Approved).ToList();
        var lastDate = c.SaleReceipts.Count > 0 ? c.SaleReceipts.Max(r => r.ReceiptDate) : (DateOnly?)null;

        return new CustomerDto(
            c.Id,
            c.Code,
            c.Name,
            c.Phone,
            c.Address,
            c.Notes,
            c.IsActive,
            c.SaleReceipts.Count,
            validSales.Sum(r => r.TotalAmount),
            lastDate,
            c.SaleReceipts.Count > 0);
    }
}
