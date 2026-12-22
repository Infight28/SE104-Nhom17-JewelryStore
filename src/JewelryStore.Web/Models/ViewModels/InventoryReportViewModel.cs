using System.ComponentModel.DataAnnotations;
using JewelryStore.Web.Models.DTOs.Reports;

namespace JewelryStore.Web.Models.ViewModels;

public sealed class InventoryReportViewModel
{
    [Required(ErrorMessage = "Vui lòng chọn tháng báo cáo.")]
    [Display(Name = "Tháng báo cáo")]
    public string YearMonth { get; set; } = "";

    public MonthlyInventoryReportDto? Report { get; set; }
}
