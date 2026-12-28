using System.Text.Json.Serialization;

namespace JewelryStore.Web.Models.DTOs.Services;

public sealed record ServiceTypeDto(
    string Id, string Name, decimal BasicPrice, bool IsActive, bool IsInUse);

public sealed class ServiceTypeFilterRequest
{
    public string? Keyword { get; set; }
    public bool? IsActive { get; set; }
}

public sealed class CreateServiceTypeRequest
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    [JsonRequired] public decimal BasicPrice { get; set; }
}

public sealed class UpdateServiceTypeRequest
{
    public string Name { get; set; } = string.Empty;
    [JsonRequired] public decimal BasicPrice { get; set; }
    [JsonRequired] public bool IsActive { get; set; } = true;
}

// Tỷ lệ lưu ở dạng 0..1: 0.70 tương ứng 70%.
public sealed record ServiceSettingsDto(decimal MinimumPrepaymentRatio);

public sealed class UpdateServiceSettingsRequest
{
    [JsonRequired] public decimal MinimumPrepaymentRatio { get; set; }
    public string? Note { get; set; }
}
