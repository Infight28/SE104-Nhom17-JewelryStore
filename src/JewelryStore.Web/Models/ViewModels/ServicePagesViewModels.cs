using JewelryStore.Web.Models.DTOs.Services;

namespace JewelryStore.Web.Models.ViewModels;

public sealed class ServiceVoucherInput
{
    public string? VoucherCode { get; set; }
    public string? InitialPaymentCode { get; set; }
    public string? VoucherDate { get; set; }
    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }
    public string? PaymentMethod { get; set; } = "Tiền mặt";
    public List<ServiceVoucherLineInput> Lines { get; set; } = [];
}

public sealed class ServiceVoucherLineInput
{
    public string? ServiceTypeId { get; set; }
    public string? ExtraCost { get; set; } = "0";
    public string? Quantity { get; set; } = "1";
    public string? PrepaidAmount { get; set; } = "0";
    public string? DeliveryDate { get; set; }
    public string? ItemDescription { get; set; }
    public string? IntakeCondition { get; set; }
    public string? Note { get; set; }
}

public sealed class ServiceCollectInput
{
    public string? PaymentCode { get; set; }
    public string? PaymentDate { get; set; }
    public string? Amount { get; set; }
    public string? PaymentMethod { get; set; } = "Tiền mặt";
    public string? Note { get; set; }
}

public sealed record ServiceVoucherListPage(ServiceOrderFilterRequest Filter,
    IReadOnlyList<ServiceOrderDto> Orders, bool IsStatusBoard, string? LineStatus);

public sealed record ServiceVoucherEditorPage(ServiceVoucherInput Input,
    IReadOnlyList<ServiceTypeDto> Types, decimal? MinimumRatio, string Today, bool CanSave);

public sealed record ServiceVoucherDetailPage(ServiceOrderDto Order,
    IReadOnlyList<ServicePaymentDto> Payments, ServiceCollectInput Payment,
    bool CanCollect, bool CanDeliver, bool CanRevert, bool PeriodOpen, string Today);
