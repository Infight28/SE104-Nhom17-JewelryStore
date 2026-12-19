using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Contracts;
using JewelryStore.Web.Services.Inventory;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Implementations;

// Repository EF Core cho module Dịch vụ/Kiểm kê/Khóa kỳ. Chỉ ghi nhận thay đổi vào DbContext;
// Service gọi IUnitOfWork.SaveChangesAsync một lần để lưu nguyên tử.
// shortcut: mã phiếu = số lớn nhất + 1 (đọc toàn bộ mã); hai người lập cùng lúc có thể trùng mã và bị
// unique index chặn (báo lỗi, không hỏng dữ liệu) — nâng cấp lên SEQUENCE của SQL Server khi dữ liệu lớn.

public sealed class EfServiceOrderRepository(ServiceModuleDbContext db) : IServiceOrderRepository
{
    public async Task<string> GenerateNextVoucherIdAsync(CancellationToken ct = default) =>
        ValidationHelpers.GenerateNextCode("PDV", await db.ServiceOrders.Select(o => o.VoucherCode).ToListAsync(ct));

    public async Task<ServiceOrderDto?> GetByIdAsync(string voucherId, CancellationToken ct = default)
    {
        // Tracking: UpdateAsync sau đó ghi đè lên chính entity này.
        var entity = await WithLines(db.ServiceOrders).FirstOrDefaultAsync(o => o.VoucherCode == voucherId, ct);
        return entity is null ? null : ToDto(entity);
    }

    public async Task<IReadOnlyList<ServiceOrderDto>> GetAllAsync(CancellationToken ct = default) =>
        (await WithLines(db.ServiceOrders).AsNoTracking().ToListAsync(ct)).Select(ToDto).ToList();

    public async Task AddAsync(ServiceOrderDto order, CancellationToken ct = default)
    {
        var entity = new ServiceOrder();
        await ApplyAsync(order, entity, ct);
        db.ServiceOrders.Add(entity);
    }

    public async Task UpdateAsync(ServiceOrderDto order, CancellationToken ct = default)
    {
        var entity = db.ServiceOrders.Local.FirstOrDefault(o => o.VoucherCode == order.VoucherId)
            ?? await WithLines(db.ServiceOrders).FirstAsync(o => o.VoucherCode == order.VoucherId, ct);
        await ApplyAsync(order, entity, ct);
    }

    private static IQueryable<ServiceOrder> WithLines(IQueryable<ServiceOrder> query) =>
        query.Include(o => o.Lines).ThenInclude(l => l.ServiceType);

    private async Task ApplyAsync(ServiceOrderDto dto, ServiceOrder entity, CancellationToken ct)
    {
        entity.VoucherCode = dto.VoucherId;
        entity.VoucherDate = dto.VoucherDate;
        entity.CustomerName = dto.CustomerName;
        entity.CustomerPhone = dto.CustomerPhone;
        entity.MinPrepayPercent = dto.MinPrepayPercent;
        entity.ApprovalStatus = dto.ApprovalStatus;
        entity.ProgressStatus = dto.ProgressStatus;
        entity.CreatorId = dto.CreatorId;
        entity.CreatorName = dto.CreatorName;
        entity.ApproverId = dto.ApproverId;
        entity.ApproverName = dto.ApproverName;
        entity.ApprovedAt = dto.ApprovedAt;
        entity.NoteReason = dto.NoteReason;

        var codes = dto.Lines.Select(l => l.ServiceTypeId).Distinct().ToList();
        var types = await db.ServiceTypes.Where(t => codes.Contains(t.Code)).ToDictionaryAsync(t => t.Code, ct);

        // Sửa phiếu có thể bớt dòng: dòng bị bỏ là orphan và bị xóa theo cascade.
        foreach (var stale in entity.Lines.Where(l => dto.Lines.All(d => d.LineId != l.LineNo)).ToList())
        {
            entity.Lines.Remove(stale);
        }

        foreach (var d in dto.Lines)
        {
            var line = entity.Lines.FirstOrDefault(l => l.LineNo == d.LineId);
            if (line is null)
            {
                line = new ServiceOrderLine { LineNo = d.LineId };
                entity.Lines.Add(line);
            }

            line.ServiceType = types[d.ServiceTypeId];
            line.ServiceTypeNameSnapshot = d.ServiceTypeName;
            line.BaseUnitPrice = d.BaseUnitPrice;
            line.ExtraCost = d.ExtraCost;
            line.Quantity = d.Quantity;
            line.PrepaidAmount = d.PrepaidAmount;
            line.CollectedAmount = d.CollectedAmount;
            line.DeliveryDate = d.DeliveryDate;
            line.LineStatus = d.LineStatus;
            line.DeliveredAt = d.DeliveredAt;
            line.Note = d.Note;
            line.StatusRevertReason = d.StatusRevertReason;
        }
    }

    private static ServiceOrderDto ToDto(ServiceOrder e) => new()
    {
        VoucherId = e.VoucherCode,
        VoucherDate = e.VoucherDate,
        CustomerName = e.CustomerName,
        CustomerPhone = e.CustomerPhone,
        MinPrepayPercent = e.MinPrepayPercent,
        ApprovalStatus = e.ApprovalStatus,
        ProgressStatus = e.ProgressStatus,
        CreatorId = e.CreatorId,
        CreatorName = e.CreatorName,
        ApproverId = e.ApproverId,
        ApproverName = e.ApproverName,
        ApprovedAt = e.ApprovedAt,
        NoteReason = e.NoteReason,
        Lines = e.Lines.OrderBy(l => l.LineNo).Select(l => new ServiceOrderLineDto
        {
            LineId = l.LineNo,
            ServiceTypeId = l.ServiceType.Code,
            ServiceTypeName = l.ServiceTypeNameSnapshot,
            BaseUnitPrice = l.BaseUnitPrice,
            ExtraCost = l.ExtraCost,
            Quantity = l.Quantity,
            PrepaidAmount = l.PrepaidAmount,
            CollectedAmount = l.CollectedAmount,
            DeliveryDate = l.DeliveryDate,
            LineStatus = l.LineStatus,
            DeliveredAt = l.DeliveredAt,
            Note = l.Note,
            StatusRevertReason = l.StatusRevertReason
        }).ToList()
    };
}

public sealed class EfServicePaymentRepository(ServiceModuleDbContext db) : IServicePaymentRepository
{
    public async Task<string> GenerateNextPaymentIdAsync(CancellationToken ct = default) =>
        ValidationHelpers.GenerateNextCode("PT", await db.ServicePayments.Select(p => p.PaymentCode).ToListAsync(ct));

    public async Task<IReadOnlyList<ServicePaymentDto>> GetByServiceVoucherIdAsync(string serviceVoucherId, CancellationToken ct = default) =>
        (await WithRefs(db.ServicePayments)
            .Where(p => p.ServiceOrder.VoucherCode == serviceVoucherId)
            .OrderBy(p => p.PaymentCode)
            .ToListAsync(ct))
        .Select(ToDto).ToList();

    public async Task<IReadOnlyList<ServicePaymentDto>> GetAllAsync(CancellationToken ct = default) =>
        (await WithRefs(db.ServicePayments).AsNoTracking().ToListAsync(ct)).Select(ToDto).ToList();

    public async Task AddAsync(ServicePaymentDto payment, CancellationToken ct = default)
    {
        // Phiếu dịch vụ có thể vừa được thêm trong cùng thao tác (chưa SaveChanges) nên tìm trong Local trước.
        var order = db.ServiceOrders.Local.FirstOrDefault(o => o.VoucherCode == payment.ServiceVoucherId)
            ?? await db.ServiceOrders.Include(o => o.Lines).FirstAsync(o => o.VoucherCode == payment.ServiceVoucherId, ct);

        db.ServicePayments.Add(new ServicePayment
        {
            PaymentCode = payment.PaymentId,
            ServiceOrder = order,
            ServiceOrderLine = payment.ServiceLineId is int lineNo ? order.Lines.First(l => l.LineNo == lineNo) : null,
            PaymentDate = payment.PaymentDate,
            Amount = payment.Amount,
            PaymentKind = payment.PaymentKind,
            PaymentMethod = payment.PaymentMethod,
            CollectorId = payment.CollectorId,
            CollectorName = payment.CollectorName,
            Note = payment.Note,
            IsCancelled = payment.IsCancelled
        });
    }

    public async Task UpdateAsync(ServicePaymentDto payment, CancellationToken ct = default)
    {
        var entity = db.ServicePayments.Local.FirstOrDefault(p => p.PaymentCode == payment.PaymentId)
            ?? await db.ServicePayments.FirstAsync(p => p.PaymentCode == payment.PaymentId, ct);

        entity.PaymentDate = payment.PaymentDate;
        entity.Amount = payment.Amount;
        entity.PaymentKind = payment.PaymentKind;
        entity.PaymentMethod = payment.PaymentMethod;
        entity.Note = payment.Note;
        entity.IsCancelled = payment.IsCancelled;
    }

    private static IQueryable<ServicePayment> WithRefs(IQueryable<ServicePayment> query) =>
        query.Include(p => p.ServiceOrder).Include(p => p.ServiceOrderLine);

    private static ServicePaymentDto ToDto(ServicePayment e) => new()
    {
        PaymentId = e.PaymentCode,
        ServiceVoucherId = e.ServiceOrder.VoucherCode,
        ServiceLineId = e.ServiceOrderLine?.LineNo,
        PaymentDate = e.PaymentDate,
        Amount = e.Amount,
        PaymentKind = e.PaymentKind,
        PaymentMethod = e.PaymentMethod,
        CollectorId = e.CollectorId,
        CollectorName = e.CollectorName,
        Note = e.Note,
        IsCancelled = e.IsCancelled
    };
}

public sealed class EfStocktakeRepository(ServiceModuleDbContext db) : IStocktakeRepository
{
    public async Task<string> GenerateNextVoucherIdAsync(CancellationToken ct = default) =>
        ValidationHelpers.GenerateNextCode("KK", await db.Stocktakes.Select(s => s.VoucherCode).ToListAsync(ct));

    public async Task<StocktakeDto?> GetByIdAsync(string voucherId, CancellationToken ct = default)
    {
        var entity = await db.Stocktakes.Include(s => s.Lines).FirstOrDefaultAsync(s => s.VoucherCode == voucherId, ct);
        return entity is null ? null : ToDto(entity);
    }

    public async Task<IReadOnlyList<StocktakeDto>> GetAllAsync(CancellationToken ct = default) =>
        (await db.Stocktakes.Include(s => s.Lines).AsNoTracking().ToListAsync(ct)).Select(ToDto).ToList();

    public async Task AddAsync(StocktakeDto stocktake, CancellationToken ct = default)
    {
        var codes = stocktake.Lines.Select(l => l.ProductId).ToList();
        var productIds = await db.Products.Where(p => codes.Contains(p.Code)).ToDictionaryAsync(p => p.Code, p => p.Id, ct);

        var entity = new Stocktake
        {
            Lines = stocktake.Lines.Select(l => new StocktakeLine
            {
                ProductId = productIds[l.ProductId],
                ProductCodeSnapshot = l.ProductId,
                ProductNameSnapshot = l.ProductName,
                CategoryNameSnapshot = l.CategoryName,
                UnitNameSnapshot = l.UnitName,
                AllowDecimalSnapshot = l.AllowDecimal,
                SystemQuantity = l.SystemQuantity,
                ActualQuantity = l.ActualQuantity,
                Reason = string.IsNullOrWhiteSpace(l.Reason) ? null : l.Reason
            }).ToList()
        };
        ApplyHeader(stocktake, entity);
        db.Stocktakes.Add(entity);
    }

    public async Task UpdateAsync(StocktakeDto stocktake, CancellationToken ct = default)
    {
        // Sau khi lập, nghiệp vụ chỉ đổi phần đầu phiếu (duyệt/từ chối); dòng kiểm kê giữ nguyên.
        var entity = db.Stocktakes.Local.FirstOrDefault(s => s.VoucherCode == stocktake.VoucherId)
            ?? await db.Stocktakes.FirstAsync(s => s.VoucherCode == stocktake.VoucherId, ct);
        ApplyHeader(stocktake, entity);
    }

    private static void ApplyHeader(StocktakeDto dto, Stocktake entity)
    {
        entity.VoucherCode = dto.VoucherId;
        entity.StocktakeDate = dto.StocktakeDate;
        entity.CreatorId = dto.CreatorId;
        entity.CreatorName = dto.CreatorName;
        entity.Note = dto.Note;
        entity.ApprovalStatus = dto.ApprovalStatus;
        entity.ApproverId = dto.ApproverId;
        entity.ApproverName = dto.ApproverName;
        entity.ApprovedAt = dto.ApprovedAt;
        entity.RejectReason = dto.RejectReason;
    }

    private static StocktakeDto ToDto(Stocktake e) => new()
    {
        VoucherId = e.VoucherCode,
        StocktakeDate = e.StocktakeDate,
        CreatorId = e.CreatorId,
        CreatorName = e.CreatorName,
        Note = e.Note,
        ApprovalStatus = e.ApprovalStatus,
        ApproverId = e.ApproverId,
        ApproverName = e.ApproverName,
        ApprovedAt = e.ApprovedAt,
        RejectReason = e.RejectReason,
        Lines = e.Lines.OrderBy(l => l.ProductCodeSnapshot).Select(l => new StocktakeLineDto
        {
            ProductId = l.ProductCodeSnapshot,
            ProductName = l.ProductNameSnapshot,
            CategoryName = l.CategoryNameSnapshot ?? string.Empty,
            UnitName = l.UnitNameSnapshot,
            AllowDecimal = l.AllowDecimalSnapshot,
            SystemQuantity = l.SystemQuantity,
            ActualQuantity = l.ActualQuantity,
            Reason = l.Reason ?? string.Empty
        }).ToList()
    };
}

/// <summary>
/// Đọc/ghi bảng AccountingPeriods dùng chung với module Mua/Bán (PeriodLockChecker của Cường đọc cùng bảng),
/// còn người thực hiện + lý do được ghi vào AccountingPeriodLogs.
/// </summary>
public sealed class EfAccountingPeriodRepository(ServiceModuleDbContext db) : IAccountingPeriodRepository
{
    public async Task<AccountingPeriodDto?> GetAsync(int year, int month, CancellationToken ct = default)
    {
        var yearMonth = $"{year:D4}-{month:D2}";
        var period = await db.AccountingPeriods.AsNoTracking().FirstOrDefaultAsync(p => p.YearMonth == yearMonth, ct);
        if (period is null)
        {
            return null;
        }

        var lastLog = await db.AccountingPeriodLogs.AsNoTracking()
            .Where(l => l.YearMonth == yearMonth)
            .OrderByDescending(l => l.Id)
            .FirstOrDefaultAsync(ct);
        return ToDto(period, lastLog);
    }

    public async Task<IReadOnlyList<AccountingPeriodDto>> GetAllAsync(CancellationToken ct = default)
    {
        var periods = await db.AccountingPeriods.AsNoTracking().OrderBy(p => p.YearMonth).ToListAsync(ct);
        var logs = await db.AccountingPeriodLogs.AsNoTracking().ToListAsync(ct);
        var lastLogByPeriod = logs.GroupBy(l => l.YearMonth).ToDictionary(g => g.Key, g => g.MaxBy(l => l.Id));
        return periods.Select(p => ToDto(p, lastLogByPeriod.GetValueOrDefault(p.YearMonth))).ToList();
    }

    public async Task UpsertAsync(AccountingPeriodDto period, CancellationToken ct = default)
    {
        var yearMonth = $"{period.Year:D4}-{period.Month:D2}";
        var entity = await db.AccountingPeriods.FirstOrDefaultAsync(p => p.YearMonth == yearMonth, ct);
        if (entity is null)
        {
            entity = new AccountingPeriod { YearMonth = yearMonth, Status = AccountingPeriodStatus.Open };
            db.AccountingPeriods.Add(entity);
        }

        var fromStatus = entity.Status;
        entity.Status = ToEnum(period.Status);
        entity.UpdatedBy = period.UpdatedById;
        entity.UpdatedAt = period.UpdatedAt ?? DateTime.Now;

        db.AccountingPeriodLogs.Add(new AccountingPeriodLog
        {
            YearMonth = yearMonth,
            FromStatus = fromStatus,
            ToStatus = entity.Status,
            ActorId = period.UpdatedById ?? string.Empty,
            ActorName = period.UpdatedByName ?? string.Empty,
            Reason = period.Reason,
            CreatedAt = entity.UpdatedAt
        });
    }

    private static AccountingPeriodDto ToDto(AccountingPeriod p, AccountingPeriodLog? lastLog) => new()
    {
        Year = int.Parse(p.YearMonth[..4]),
        Month = int.Parse(p.YearMonth[5..]),
        Status = p.Status switch
        {
            AccountingPeriodStatus.Locked => AccountingPeriodStatuses.Locked,
            AccountingPeriodStatus.Closed => AccountingPeriodStatuses.Closed,
            _ => AccountingPeriodStatuses.Open
        },
        UpdatedById = p.UpdatedBy,
        UpdatedByName = lastLog?.ActorName,
        UpdatedAt = p.UpdatedAt,
        Reason = lastLog?.Reason
    };

    private static AccountingPeriodStatus ToEnum(string status) => status switch
    {
        AccountingPeriodStatuses.Locked => AccountingPeriodStatus.Locked,
        AccountingPeriodStatuses.Closed => AccountingPeriodStatus.Closed,
        AccountingPeriodStatuses.Open => AccountingPeriodStatus.Open,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Trạng thái kỳ kế toán không hợp lệ.")
    };
}

public sealed class EfServiceCatalogProvider(ServiceModuleDbContext db, IConfiguration configuration) : IServiceCatalogProvider
{
    public Task<ServiceCatalogSnapshot?> GetByIdAsync(string serviceTypeId, CancellationToken ct = default) =>
        db.ServiceTypes.AsNoTracking()
            .Where(t => t.Code == serviceTypeId)
            .Select(t => new ServiceCatalogSnapshot(t.Code, t.Name, t.BaseUnitPrice, t.IsActive))
            .FirstOrDefaultAsync(ct);

    // shortcut: tỷ lệ trả trước tối thiểu (QĐ6/QĐ15) đọc từ cấu hình, mặc định 50%; chuyển sang bảng quy định
    // khi màn hình "Quy định" có Backend lưu DB (phiếu cũ vẫn giữ snapshot MinPrepayPercent).
    public Task<decimal> GetMinPrepayPercentAsync(CancellationToken ct = default) =>
        Task.FromResult(configuration.GetValue("ServiceRules:MinPrepayPercent", 50m));
}

/// <summary>Tồn hệ thống theo ngày lấy từ InventoryService (logic sổ kho của module Mua/Bán), không tự tính lại.</summary>
public sealed class InventoryStockLookupProvider(IInventoryService inventoryService, ServiceModuleDbContext db) : IStockLookupProvider
{
    public async Task<IReadOnlyList<StockAsOfDto>> GetStockAsOfDateAsync(DateOnly asOfDate, CancellationToken ct = default)
    {
        var stock = await inventoryService.GetStockAsOfDateAsync(asOfDate, null, ct);
        var typeNames = await db.Products.AsNoTracking()
            .Select(p => new { p.Code, TypeName = p.ProductType.Name })
            .ToDictionaryAsync(x => x.Code, x => x.TypeName, ct);

        return stock.Select(s => new StockAsOfDto
        {
            ProductId = s.ProductCode,
            ProductName = s.ProductName,
            CategoryName = typeNames.GetValueOrDefault(s.ProductCode, string.Empty),
            UnitName = s.UnitName,
            AllowDecimal = s.AllowDecimal,
            SystemQuantity = s.StockQuantity
        }).ToList();
    }
}
